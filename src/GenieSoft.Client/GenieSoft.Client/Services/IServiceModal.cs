using System.Threading.Tasks;
using GenieSoft.Client.ViewModels.Modals;

namespace GenieSoft.Client.Services;

/// <summary>Ouvre et pilote la modal active de l'application (au plus une à
/// la fois — voir docs/superpowers/specs/2026-09-18-modal-host-avalonia-design.md).
/// Référencer <see cref="ModalViewModelBase{TResult}"/> depuis Services est
/// délibéré : ce service doit connaître le contrat des ViewModels qu'il
/// gère, exactement comme MainViewModel.Ecrans connaît des types de Views.</summary>
public interface IServiceModal
{
    /// <summary>Le ViewModel de la modal actuellement affichée, ou null si aucune.</summary>
    object? ModalActif { get; }

    /// <summary>Affiche <paramref name="viewModel"/> comme modal active et
    /// attend sa fermeture. Lève <see cref="System.InvalidOperationException"/>
    /// si une modal est déjà active.</summary>
    Task<TResult?> OuvrirAsync<TResult>(ModalViewModelBase<TResult> viewModel);
}
