using GenieSoft.Domain.Enums;

namespace GenieSoft.Domain.Regles;

public sealed record NiveauExistant(Guid Id, string Nom, Cycle Cycle);

/// <summary>Règles de création et de renommage d'un niveau scolaire (RAPPORT.md §96, Phase 1) : nom non vide, propre, unique DANS
/// SON CYCLE (comparaison sans casse ni accents : « 6ème » = « 6EME »), et au plus 20 niveaux par cycle.</summary>
public static class ReglesNiveauClasse
{
    public const string ChampNom = "Nom";

    public const int LongueurNomMax = 50;
    public const int NiveauxParCycleMax = 20;

    public static string LibelleCycle(Cycle cycle) => cycle switch
    {
        Cycle.Prescolaire => "Jardin d'enfants",
        Cycle.Primaire => "Primaire",
        Cycle.College => "Collège",
        Cycle.Lycee => "Lycée",
        _ => cycle.ToString(),
    };

    public static ResultatValidation Valider(string? nom, Cycle cycle, IEnumerable<NiveauExistant> existants, Guid? ignorerId = null)
    {
        var resultat = new ResultatValidation();
        var duCycle = existants.Where(n => n.Cycle == cycle && n.Id != ignorerId).ToList();

        var propre = TexteNormalise.Nettoyer(nom);
        if (propre.Length == 0)
        {
            return resultat.AjouterErreur(ChampNom, "Le nom est obligatoire (ex. « 6ème »).");
        }

        if (propre.Length > LongueurNomMax)
        {
            return resultat.AjouterErreur(ChampNom, $"Le nom ne peut pas dépasser {LongueurNomMax} caractères.");
        }

        if (TexteNormalise.ContientCaracteresInterdits(propre))
        {
            return resultat.AjouterErreur(ChampNom, "Le nom contient des caractères non autorisés. Utilisez des lettres, des chiffres et des tirets.");
        }

        var cle = TexteNormalise.Cle(propre);
        if (cle.Length == 0)
        {
            return resultat.AjouterErreur(ChampNom, "Le nom doit contenir au moins une lettre ou un chiffre.");
        }

        if (duCycle.Any(n => TexteNormalise.Cle(n.Nom) == cle))
        {
            return resultat.AjouterErreur(ChampNom, $"Un niveau nommé {propre} existe déjà dans le cycle {LibelleCycle(cycle)}.");
        }

        if (ignorerId is null && duCycle.Count >= NiveauxParCycleMax)
        {
            resultat.AjouterErreur(ChampNom, $"Le cycle {LibelleCycle(cycle)} compte déjà {NiveauxParCycleMax} niveaux : c'est le maximum.");
        }

        return resultat;
    }
}
