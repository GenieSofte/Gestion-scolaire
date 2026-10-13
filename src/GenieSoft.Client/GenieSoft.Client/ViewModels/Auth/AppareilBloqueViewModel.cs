using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Auth;

/// <summary>Écran affiché à la place du tableau de bord quand
/// ConnexionViewModel.EstAppareilBloque est vrai — jamais de blocage sans message clair
/// (voir docs/superpowers/specs/2026-10-12-licence-appareil-design.md).</summary>
public sealed partial class AppareilBloqueViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial string Message { get; set; } = string.Empty;

    public AppareilBloqueViewModel(string message) => Message = message;
}
