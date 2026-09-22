using GenieSoft.Client.ViewModels.Enseignants;

namespace GenieSoft.Client.Services;

/// <summary>Transmet l'enseignant à afficher à la prochaine construction
/// d'EnseignantsFicheViewModel, quand la navigation vient
/// d'EnseignantsListeViewModel (bouton "Ouvrir la fiche complète" du volet de
/// consultation) — même patron que ContexteFicheEleve, lu une seule fois par
/// le constructeur puis remis à null immédiatement.</summary>
public static class ContexteFicheEnseignant
{
    public static EnseignantLigne? Prochain { get; set; }
}
