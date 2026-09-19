using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.ViewModels.Modals;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation par défaut d'<see cref="IServiceModal"/>. Classe
/// instanciable (pas seulement statique) pour que les tests construisent
/// leurs propres instances isolées ; l'application réelle utilise
/// <see cref="Instance"/> — même esprit de singleton statique que
/// <see cref="SessionUtilisateur"/>, en plus testable.</summary>
public sealed partial class ServiceModal : ObservableObject, IServiceModal
{
    /// <summary>L'unique instance utilisée par l'application réelle.</summary>
    public static ServiceModal Instance { get; } = new();

    [ObservableProperty]
    public partial object? ModalActif { get; set; }

    public Task<TResult?> OuvrirAsync<TResult>(ModalViewModelBase<TResult> viewModel)
    {
        if (ModalActif is not null)
            throw new InvalidOperationException("Une modal est déjà active — impossible d'en ouvrir une deuxième.");

        var tcs = new TaskCompletionSource<TResult?>();
        viewModel.Rattacher(resultat =>
        {
            ModalActif = null;
            tcs.SetResult(resultat);
        });

        ModalActif = viewModel;
        return tcs.Task;
    }

    public async Task<bool> ConfirmerAsync(
        string titre, string message, Func<CancellationToken, Task> actionSiConfirme,
        string texteConfirmer = "Confirmer", string texteAnnuler = "Annuler", bool destructif = false)
    {
        var modal = new ConfirmationViewModel(titre, message, actionSiConfirme, texteConfirmer, texteAnnuler, destructif);
        bool? resultat = await OuvrirAsync<bool>(modal);
        return resultat ?? false;
    }
}
