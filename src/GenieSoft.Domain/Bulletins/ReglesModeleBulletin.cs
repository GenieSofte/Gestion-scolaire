using GenieSoft.Domain.Regles;

namespace GenieSoft.Domain.Bulletins;

/// <summary>Règles de validation d'un modèle de bulletin (RAPPORT.md §114.6.11) : fonctions pures, le même message sous le
/// champ du concepteur, dans le service local et dans le handler serveur.</summary>
public static class ReglesModeleBulletin
{
    public const string ChampNom = "Nom";
    public const string ChampComposantes = "Composantes";
    public const string ChampDistinctions = "Distinctions";
    public const string ChampDecision = "Decision";
    public const string ChampEntete = "Entete";
    public const string ChampEchelle = "EchelleAppreciation";

    public const int LongueurNomMax = 80;
    public const int LongueurLibelleMax = 40;
    public const int LongueurLigneEnteteMax = 80;
    public const int NombreLignesEnteteMax = 6;

    /// <param name="autresNoms">Noms des autres modèles de l'école (hors celui modifié) : le nom doit être unique.</param>
    public static ResultatValidation Valider(string? nom, DefinitionModeleBulletin definition, IEnumerable<string> autresNoms)
    {
        var resultat = new ResultatValidation();
        var calcul = definition.Calcul;
        var presentation = definition.Presentation;

        var nomPropre = TexteNormalise.Nettoyer(nom);
        if (nomPropre.Length == 0)
        {
            resultat.AjouterErreur(ChampNom, "Le nom du modèle est obligatoire.");
        }
        else if (nomPropre.Length > LongueurNomMax)
        {
            resultat.AjouterErreur(ChampNom, $"Le nom du modèle ne peut pas dépasser {LongueurNomMax} caractères.");
        }
        else if (autresNoms.Any(n => TexteNormalise.Cle(n) == TexteNormalise.Cle(nomPropre)))
        {
            resultat.AjouterErreur(ChampNom, "Un autre modèle de l'école porte déjà ce nom.");
        }

        if (calcul.Composantes.Count == 0)
        {
            resultat.AjouterErreur(ChampComposantes, "Ajoutez au moins une composante de notes (ex. « Notes de classe »).");
        }
        else if (calcul.Composantes.Any(c => !LibelleValide(c.Libelle)))
        {
            resultat.AjouterErreur(ChampComposantes, $"Chaque composante a un libellé de 1 à {LongueurLibelleMax} caractères.");
        }
        else if (calcul.Composantes.Any(c => c.Poids <= 0))
        {
            resultat.AjouterErreur(ChampComposantes, "Le poids d'une composante doit être supérieur à 0.");
        }
        else if (calcul.Composantes.Any(c => c.Categories.Count == 0))
        {
            resultat.AjouterErreur(ChampComposantes, "Chaque composante regroupe au moins une catégorie d'évaluation.");
        }
        else if (calcul.Composantes.SelectMany(c => c.Categories.Distinct()).GroupBy(c => c).Any(g => g.Count() > 1))
        {
            resultat.AjouterErreur(ChampComposantes, "Une catégorie d'évaluation ne peut appartenir qu'à une seule composante.");
        }

        var seuils = calcul.Distinctions.Select(d => d.Seuil).ToList();
        if (calcul.Distinctions.Any(d => !LibelleValide(d.Libelle)))
        {
            resultat.AjouterErreur(ChampDistinctions, $"Chaque distinction a un libellé de 1 à {LongueurLibelleMax} caractères.");
        }
        else if (seuils.Any(s => s is < 0 or > 20))
        {
            resultat.AjouterErreur(ChampDistinctions, "Les seuils des distinctions sont compris entre 0 et 20.");
        }
        else if (seuils.Zip(seuils.Skip(1)).Any(p => p.Second <= p.First))
        {
            resultat.AjouterErreur(ChampDistinctions, "Les seuils des distinctions doivent être croissants (ex. 12, 14, 16).");
        }

        if (calcul.SeuilDecision is < 0 or > 20)
        {
            resultat.AjouterErreur(ChampDecision, "Le seuil de décision est compris entre 0 et 20.");
        }
        else if (!LibelleValide(calcul.LibelleDecisionFavorable) || !LibelleValide(calcul.LibelleDecisionDefavorable)
                 || calcul.AutresDecisions.Any(d => !LibelleValide(d)))
        {
            resultat.AjouterErreur(ChampDecision, $"Chaque décision a un libellé de 1 à {LongueurLibelleMax} caractères.");
        }

        if (!LibelleValide(presentation.Titre, LongueurLigneEnteteMax))
        {
            resultat.AjouterErreur(ChampEntete, $"Le titre du bulletin est obligatoire ({LongueurLigneEnteteMax} caractères au plus).");
        }
        else if (presentation.LignesEntete.Count > NombreLignesEnteteMax)
        {
            resultat.AjouterErreur(ChampEntete, $"L'en-tête compte au plus {NombreLignesEnteteMax} lignes.");
        }
        else if (presentation.LignesEntete.Any(l => (l ?? string.Empty).Length > LongueurLigneEnteteMax))
        {
            resultat.AjouterErreur(ChampEntete, $"Une ligne d'en-tête ne peut pas dépasser {LongueurLigneEnteteMax} caractères.");
        }

        var echelle = presentation.EchelleAppreciation.Select(s => s.Seuil).ToList();
        if (presentation.EchelleAppreciation.Any(s => !LibelleValide(s.Libelle)))
        {
            resultat.AjouterErreur(ChampEchelle, $"Chaque appréciation a un libellé de 1 à {LongueurLibelleMax} caractères.");
        }
        else if (echelle.Any(s => s is < 0 or > 20) || echelle.Zip(echelle.Skip(1)).Any(p => p.Second <= p.First))
        {
            resultat.AjouterErreur(ChampEchelle, "Les seuils des appréciations sont croissants et compris entre 0 et 20.");
        }

        return resultat;
    }

    private static bool LibelleValide(string? libelle, int longueurMax = LongueurLibelleMax)
    {
        var propre = TexteNormalise.Nettoyer(libelle);
        return propre.Length > 0 && propre.Length <= longueurMax;
    }
}
