using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modal générique de confirmation, réutilisée pour toute
/// confirmation destructive de l'application (Archiver/Désactiver/Supprimer
/// — voir docs/superpowers/specs/2026-09-18-modal-host-avalonia-design.md).
/// Reste ouverte pendant l'exécution de <see cref="_actionSiConfirme"/> :
/// affiche un indicateur de chargement puis, en cas d'échec, un message
/// d'erreur inline SANS se fermer, pour que l'utilisateur puisse réessayer —
/// jamais un travail silencieux après fermeture immédiate.</summary>
public sealed partial class ConfirmationViewModel : ModalViewModelBase<bool>
{
    private readonly Func<CancellationToken, Task> _actionSiConfirme;

    public string Titre { get; }
    public string Message { get; }
    public string TexteConfirmer { get; }
    public string TexteAnnuler { get; }
    public bool EstDestructif { get; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public ConfirmationViewModel(
        string titre, string message, Func<CancellationToken, Task> actionSiConfirme,
        string texteConfirmer, string texteAnnuler, bool destructif)
    {
        Titre = titre;
        Message = message;
        _actionSiConfirme = actionSiConfirme;
        TexteConfirmer = texteConfirmer;
        TexteAnnuler = texteAnnuler;
        EstDestructif = destructif;
    }

    [RelayCommand]
    private async Task ConfirmerAsync()
    {
        MessageErreur = null;
        EstEnCours = true;
        try
        {
            await _actionSiConfirme(CancellationToken.None);
            Fermer(true);
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = ex.Message;
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler() => Fermer(false);
}
