namespace GenieSoft.Domain.Regles;

/// <summary>Un type de frais déjà présent (actif), pour la détection des doublons.</summary>
public sealed record TypeFraisExistant(Guid Id, string Nom, bool Systeme);

/// <summary>Règles de création et de renommage d'un type de frais (RAPPORT.md §100, Phase 1). Fonction pure : la MÊME règle sert à l'interface
/// (message sous le champ), au service local hors ligne et à toute autre couche, donc le même texte partout. L'unicité se juge sur une clé
/// normalisée (casse, accents, espaces et ponctuation ignorés) : « Scolarité » et « SCOLARITE » sont le même type.</summary>
public static class ReglesTypeFrais
{
    public const string ChampNom = "Nom";

    public const int LongueurMin = 2;

    public const int LongueurMax = 60;

    /// <summary>Nombre maximal de types de frais ACTIFS (fournis par GénieSchool compris).</summary>
    public const int NombreMax = 30;

    /// <param name="actifs">Les types non archivés (système compris).</param>
    /// <param name="ignorerId">Le type en cours de renommage : il ne se compare pas à lui-même.</param>
    /// <param name="creation">Vrai pour une création : le plafond du nombre de types ne s'applique alors qu'à elle.</param>
    public static ResultatValidation Valider(string? nom, IEnumerable<TypeFraisExistant> actifs, Guid? ignorerId = null, bool creation = true)
    {
        var resultat = new ResultatValidation();
        var propre = TexteNormalise.Nettoyer(nom);

        var defaut = ReglesLibelleFrais.Verifier(propre, LongueurMin, LongueurMax, "Le nom du type de frais", "Scolarité");
        if (defaut is not null)
        {
            return resultat.AjouterErreur(ChampNom, defaut);
        }

        var existants = actifs.Where(t => t.Id != ignorerId).ToList();
        var cle = TexteNormalise.Cle(propre);
        var equivalent = existants.FirstOrDefault(t => TexteNormalise.Cle(t.Nom) == cle);
        if (equivalent is not null)
        {
            return resultat.AjouterErreur(ChampNom, $"Un type de frais équivalent existe déjà : « {equivalent.Nom} ».");
        }

        if (creation && existants.Count >= NombreMax)
        {
            resultat.AjouterErreur(ChampNom, $"Vous avez déjà {NombreMax} types de frais : c'est le maximum. Archivez ceux qui ne servent plus.");
        }

        return resultat;
    }
}
