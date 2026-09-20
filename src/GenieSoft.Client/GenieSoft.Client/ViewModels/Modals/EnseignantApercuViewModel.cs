using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.ViewModels.Enseignants;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>
/// Modale autonome de consultation rapide d'un enseignant (2026-09-20),
/// ouverte par un clic sur une ligne d'EnseignantsListeView via le ModalHost
/// (IServiceModal) — remplace le volet latéral flottant précédent, qui
/// n'était pas une vraie modale et obligeait à remonter en haut de la fiche
/// complète pour revoir le nom/l'action "Ouvrir la fiche complète" une fois
/// descendu dans son contenu. Cette modale est volontairement compacte (pas
/// de ScrollViewer interne, tout tient dans ModalW) : nom et action restent
/// visibles en permanence par construction, pas par un en-tête figé fragile.
///
/// Fermer(true) signale à EnseignantsListeViewModel d'ouvrir la fiche
/// complète après fermeture (voir OuvrirFicheComplete) ; Fermer(false) est
/// une simple fermeture.
/// </summary>
public sealed partial class EnseignantApercuViewModel : ModalViewModelBase<bool>
{
    public EnseignantLigne Enseignant { get; }

    public EnseignantApercuViewModel(EnseignantLigne enseignant)
    {
        Enseignant = enseignant;
    }

    [RelayCommand]
    private void OuvrirFicheComplete() => Fermer(true);

    [RelayCommand]
    private void Annuler() => Fermer(false);
}
