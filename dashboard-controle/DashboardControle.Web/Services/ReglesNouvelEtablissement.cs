namespace DashboardControle.Web.Services;

/// <summary>Saisie de « Nouvel établissement » : un message par champ. Mêmes bornes que AmorcerEtablissementValidator
/// (src/GenieSoft.Application/Amorcage/Commands/AmorcerEtablissement/), dupliquées volontairement : ce projet n'a aucune
/// référence vers GenieSoft.Application.</summary>
public static class ReglesNouvelEtablissement
{
    public const int LongueurNomEtablissement = 200;
    public const int LongueurNomUtilisateur = 100;
    public const int LongueurMinimaleMotDePasse = 12;
    public const int LongueurNomComplet = 200;

    /// <summary>Erreurs par nom de propriété de la page ; vide si la saisie est correcte.</summary>
    public static IReadOnlyDictionary<string, string> Verifier(
        string? codePays, IReadOnlyCollection<string> codesConnus, string? nomEtablissement, int secteur,
        string? nomUtilisateurAdmin, string? motDePasseAdmin, string? nomCompletAdmin)
    {
        var erreurs = new Dictionary<string, string>();

        if (string.IsNullOrWhiteSpace(codePays))
            erreurs["CodePays"] = "Choisissez le pays de l'établissement dans la liste.";
        else if (!codesConnus.Contains(codePays))
            erreurs["CodePays"] = "Ce pays n'est pas dans le référentiel : choisissez-le dans la liste.";

        Texte(erreurs, "NomEtablissement", nomEtablissement, LongueurNomEtablissement,
            "Le nom de l'établissement est obligatoire.", "Le nom de l'établissement");

        if (secteur is not (0 or 1))
            erreurs["Secteur"] = "Choisissez le secteur : public ou privé.";

        Texte(erreurs, "NomUtilisateurAdmin", nomUtilisateurAdmin, LongueurNomUtilisateur,
            "Le nom d'utilisateur de l'administrateur est obligatoire.", "Le nom d'utilisateur de l'administrateur");

        if (string.IsNullOrEmpty(motDePasseAdmin))
            erreurs["MotDePasseAdmin"] = "Le mot de passe de l'administrateur est obligatoire.";
        else if (motDePasseAdmin.Length < LongueurMinimaleMotDePasse)
            erreurs["MotDePasseAdmin"] =
                $"Le mot de passe doit contenir au moins {LongueurMinimaleMotDePasse} caractères (il en a {motDePasseAdmin.Length}).";

        Texte(erreurs, "NomCompletAdmin", nomCompletAdmin, LongueurNomComplet,
            "Le nom complet de l'administrateur est obligatoire.", "Le nom complet de l'administrateur");

        return erreurs;
    }

    private static void Texte(Dictionary<string, string> erreurs, string champ, string? valeur, int max, string siVide, string libelle)
    {
        if (string.IsNullOrWhiteSpace(valeur))
            erreurs[champ] = siVide;
        else if (valeur.Length > max) // longueur brute, comme MaximumLength côté serveur
            erreurs[champ] = $"{libelle} ne peut pas dépasser {max} caractères.";
    }
}
