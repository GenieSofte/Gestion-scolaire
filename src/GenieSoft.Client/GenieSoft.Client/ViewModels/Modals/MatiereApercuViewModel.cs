using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.ViewModels.Matieres;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>
/// Modale autonome de consultation rapide d'une matière (2026-09-20), ouverte
/// par un clic sur une ligne de MatieresListeView via le ModalHost — même
/// patron qu'EnseignantApercuViewModel/ClasseApercuViewModel : un résumé
/// compact (nom, cycles, coefficients, nombre de classes/enseignants), pas
/// un formulaire, tient entièrement dans ModalW sans défilement interne.
///
/// Fermer(true) signale à MatieresListeViewModel d'ouvrir la fiche complète
/// après fermeture ; Fermer(false) est une simple fermeture.
/// </summary>
public sealed partial class MatiereApercuViewModel : ModalViewModelBase<bool>
{
    public MatiereLigne Matiere { get; }

    public MatiereApercuViewModel(MatiereLigne matiere)
    {
        Matiere = matiere;
    }

    [RelayCommand]
    private void OuvrirFicheComplete() => Fermer(true);

    [RelayCommand]
    private void Annuler() => Fermer(false);
}
