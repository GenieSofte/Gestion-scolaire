using GenieSoft.Client.ViewModels.Utilisateurs;

namespace GenieSoft.Client.Services;

/// <summary>Transmet l'utilisateur à afficher à la prochaine construction
/// d'UtilisateursFicheViewModel, quand la navigation vient de
/// UtilisateursListeViewModel ("Voir la fiche" du menu de ligne) — même
/// patron que ContexteFicheClasse/ContexteFicheEnseignant/ContexteFicheMatiere,
/// lu une seule fois par le constructeur puis remis à null immédiatement.</summary>
public static class ContexteFicheUtilisateur
{
    public static UtilisateurLigne? Prochain { get; set; }
}
