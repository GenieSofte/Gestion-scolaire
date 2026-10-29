using System.Collections.Generic;

namespace GenieSoft.Client.Services;

/// <summary>
/// Écrans d'un compte Enseignant (RAPPORT.md §145) : une liste blanche, plutôt qu'une liste de ce qui est interdit, pour qu'un écran ajouté
/// plus tard soit fermé par défaut. Appliquée au menu ET à toute navigation (menu, lien d'un autre écran, recherche Ctrl+K) : masquer une
/// entrée ne suffit pas.
/// </summary>
public static class AccesEcransEnseignant
{
    /// <summary>Entrées du menu laissées à un enseignant.</summary>
    public static readonly IReadOnlySet<string> Menu = new HashSet<string>
    {
        "tableau-de-bord", "eleves", "classes", "emploi-du-temps", "notes", "presences",
    };

    private static readonly HashSet<string> Autorisees =
    [
        .. Menu,
        "eleves-fiche", "classes-fiche", "bulletin",
        "enseignants-tableau-de-bord", "enseignants-emploi-du-temps",
        // Écrans de session, toujours accessibles.
        "premiere-connexion", "connexion", "mot-de-passe-oublie", "appareil-bloque", "etablissement-suspendu", "deconnexion",
    ];

    /// <summary>Le tableau de bord et l'emploi du temps d'un enseignant sont toujours les siens.</summary>
    public static string Rediriger(string cle) => cle switch
    {
        "tableau-de-bord" => "enseignants-tableau-de-bord",
        "emploi-du-temps" => "enseignants-emploi-du-temps",
        _ => cle,
    };

    public static bool EstAutorisee(string cle) => Autorisees.Contains(cle);
}
