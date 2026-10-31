using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GenieSoft.Client.ViewModels.Auth;

/// <summary>Écran affiché à la place de la connexion quand
/// ConnexionViewModel.EstEtablissementSuspendu est vrai — voir
/// docs/superpowers/specs/2026-10-13-suspension-etablissement-design.md.</summary>
public sealed partial class EtablissementSuspenduViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial string Message { get; set; } = string.Empty;

    public EtablissementSuspenduViewModel(string message) => Message = message;

    /// <summary>Levé par « Retour à la connexion » : sans ce bouton, il fallait fermer l'application pour sortir de cet écran (signalé le 2026-10-31).</summary>
    public event EventHandler? RetourConnexionDemande;

    [RelayCommand]
    private void RetourConnexion() => RetourConnexionDemande?.Invoke(this, EventArgs.Empty);
}
