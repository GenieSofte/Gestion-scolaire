using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Auth;

/// <summary>Écran affiché à la place de la connexion quand
/// ConnexionViewModel.EstEtablissementSuspendu est vrai — voir
/// docs/superpowers/specs/2026-10-13-suspension-etablissement-design.md.</summary>
public sealed partial class EtablissementSuspenduViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial string Message { get; set; } = string.Empty;

    public EtablissementSuspenduViewModel(string message) => Message = message;
}
