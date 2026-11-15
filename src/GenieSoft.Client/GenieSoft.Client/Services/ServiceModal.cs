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

    private Action? _fermerActive;

    /// <summary>Ferme la modal affichée sans résultat (comme « Annuler ») : la déconnexion doit pouvoir passer devant le guide ouvert.</summary>
    public void FermerActive() => _fermerActive?.Invoke();

    public Task<TResult?> OuvrirAsync<TResult>(ModalViewModelBase<TResult> viewModel)
    {
        if (ModalActif is not null)
            throw new InvalidOperationException("Une modal est déjà active — impossible d'en ouvrir une deuxième.");

        var tcs = new TaskCompletionSource<TResult?>();
        _fermerActive = () =>
        {
            _fermerActive = null;
            ModalActif = null;
            tcs.TrySetResult(default);
        };
        viewModel.Rattacher(resultat =>
        {
            _fermerActive = null;
            ModalActif = null;
            // TrySetResult (pas SetResult) : ModalViewModelBase.Fermer efface
            // désormais son délégué après le premier appel (Fix 4), donc un
            // deuxième appel ne devrait plus jamais atteindre ce lambda — mais
            // si un ViewModel concret appelait malgré tout Fermer() deux fois
            // avant ce durcissement, SetResult sur une TaskCompletionSource
            // déjà résolue lève une InvalidOperationException ; TrySetResult
            // rend un double appel inoffensif au lieu de faire planter
            // l'appelant de OuvrirAsync.
            tcs.TrySetResult(resultat);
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
