using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.Services;

/// <summary>Transmet l'élève à afficher à la prochaine construction
/// d'ElevesFicheViewModel, quand la navigation vient d'ElevesListeViewModel
/// (bouton "Ouvrir la fiche complète" du volet de consultation, Task 6). Lu
/// UNE SEULE FOIS par le constructeur d'ElevesFicheViewModel puis remis à
/// null immédiatement, pour qu'une sélection de "Fiche élève" depuis le
/// sélecteur de démonstration (MainViewModel.Ecrans) ne réutilise jamais par
/// accident le contexte d'une navigation précédente. Même précédent que
/// SessionUtilisateur/ServiceModal.Instance : aucun conteneur DI n'existe
/// dans ce projet.</summary>
public static class ContexteFicheEleve
{
    public static EleveLigne? Prochain { get; set; }
}
