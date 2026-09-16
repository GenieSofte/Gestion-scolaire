using System.Reflection;
using System.Text.Json;

namespace GenieSoft.Domain.Common;

public sealed record ConflitChamp(string NomChamp, object? ValeurLocale, object? ValeurEntrante, DateTime Horodatage);

public sealed record ResultatFusion(IReadOnlyList<ConflitChamp> Conflits)
{
    public bool AUnConflit => Conflits.Count > 0;
}

/// <summary>
/// Algorithme de fusion par champ (spec "mécanisme de suivi des
/// changements") — LE MÊME code sert au push serveur ET au pull client :
/// pour chaque champ entrant, l'horodatage le plus récent gagne ; des
/// horodatages égaux avec des valeurs différentes sont un vrai conflit,
/// journalisé par l'appelant (JournalConflit côté serveur) sans jamais
/// modifier l'entité. Utilise la réflexion pour lire/écrire des propriétés
/// à setter privé par leur nom : c'est ce qui rend ce mécanisme générique
/// plutôt que d'exiger un câblage écrit à la main par entité.
/// </summary>
public static class FusionChampsHelper
{
    public static ResultatFusion AppliquerChangement(
        EntiteBase entite,
        IReadOnlyDictionary<string, JsonElement> champsEntrants,
        IReadOnlyDictionary<string, DateTime> horodatagesEntrants)
    {
        var horodatagesActuels = entite.ObtenirHorodatagesChamps();
        var conflits = new List<ConflitChamp>();
        var type = entite.GetType();

        foreach (var (nomChamp, horodatageEntrant) in horodatagesEntrants)
        {
            var proprieteInfo = type.GetProperty(nomChamp, BindingFlags.Public | BindingFlags.Instance);
            if (proprieteInfo is null || !champsEntrants.TryGetValue(nomChamp, out var elementEntrant))
            {
                continue;
            }

            var aUnHorodatageActuel = horodatagesActuels.TryGetValue(nomChamp, out var horodatageActuel);

            if (!aUnHorodatageActuel || horodatageEntrant > horodatageActuel)
            {
                var valeurEntrante = elementEntrant.Deserialize(proprieteInfo.PropertyType);
                proprieteInfo.SetValue(entite, valeurEntrante);
                horodatagesActuels[nomChamp] = horodatageEntrant;
            }
            else if (horodatageEntrant == horodatageActuel)
            {
                var valeurActuelle = proprieteInfo.GetValue(entite);
                var valeurEntrante = elementEntrant.Deserialize(proprieteInfo.PropertyType);
                if (!Equals(valeurActuelle, valeurEntrante))
                {
                    conflits.Add(new ConflitChamp(nomChamp, valeurActuelle, valeurEntrante, horodatageEntrant));
                }
            }
            // horodatageEntrant < horodatageActuel : la valeur locale est plus récente, l'entrant est ignoré.
        }

        entite.DefinirHorodatagesChamps(horodatagesActuels);
        return new ResultatFusion(conflits);
    }

    /// <summary>
    /// Reconstruit une entité reçue par synchronisation en passant par son
    /// constructeur privé sans paramètre (convention EF de matérialisation,
    /// respectée par toutes les entités de EntitesSynchronisables), puis lui
    /// applique les champs entrants via AppliquerChangement — une entité
    /// neuve a HorodatagesChamps = "{}", donc chaque champ entrant y est vu
    /// comme jamais vu localement et appliqué : création et modification
    /// deviennent le même chemin de code, générique pour toute entité.
    /// </summary>
    public static EntiteBase CreerEtAppliquer(
        Type typeEntite,
        Guid id,
        IReadOnlyDictionary<string, JsonElement> champs,
        IReadOnlyDictionary<string, DateTime> horodatages)
    {
        var entite = (EntiteBase)Activator.CreateInstance(typeEntite, nonPublic: true)!;
        typeof(EntiteBase).GetProperty(nameof(EntiteBase.Id))!.SetValue(entite, id);
        // DateCreation est volontairement exclue du suivi par
        // HorodatageChampsInterceptor.ProprietesIgnorees : elle n'est donc
        // jamais transmise par la synchronisation et AppliquerChangement ne
        // peut pas la poser. Sans ce tampon, toute entité reçue par ce chemin
        // resterait à DateTime.MinValue (soit -infinity côté PostgreSQL).
        typeof(EntiteBase).GetProperty(nameof(EntiteBase.DateCreation))!.SetValue(entite, DateTime.UtcNow);
        AppliquerChangement(entite, champs, horodatages);
        return entite;
    }

    /// <summary>
    /// Contrepartie générique côté pull : extrait uniquement les champs
    /// nommés (typiquement entite.ObtenirHorodatagesChamps().Keys — les
    /// champs qu'HorodatageChampsInterceptor a effectivement horodatés),
    /// sans liste de champs à maintenir par entité.
    /// </summary>
    public static Dictionary<string, JsonElement> ExtraireChamps(EntiteBase entite, IEnumerable<string> nomsChamps)
    {
        var type = entite.GetType();
        var champs = new Dictionary<string, JsonElement>();

        foreach (var nom in nomsChamps)
        {
            var proprieteInfo = type.GetProperty(nom, BindingFlags.Public | BindingFlags.Instance);
            if (proprieteInfo is null)
            {
                continue;
            }

            champs[nom] = JsonSerializer.SerializeToElement(proprieteInfo.GetValue(entite), proprieteInfo.PropertyType);
        }

        return champs;
    }
}
