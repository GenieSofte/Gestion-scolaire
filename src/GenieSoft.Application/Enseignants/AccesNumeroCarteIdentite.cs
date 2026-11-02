namespace GenieSoft.Application.Enseignants;

/// <summary>Le numéro de carte d'identité d'un enseignant n'est lu et écrit que par les comptes qui peuvent créer ou modifier
/// un enseignant : liste de l'Api, téléchargement vers les postes et poussée depuis un poste appliquent la même règle.</summary>
public static class AccesNumeroCarteIdentite
{
    public static readonly string[] Permissions = ["enseignant.creer", "enseignant.modifier"];

    public static bool Autorise(IEnumerable<string>? permissions) => permissions is not null && permissions.Any(Permissions.Contains);
}
