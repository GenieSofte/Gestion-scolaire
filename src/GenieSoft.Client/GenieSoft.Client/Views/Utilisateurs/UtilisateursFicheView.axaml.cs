using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.ViewModels.Utilisateurs;

namespace GenieSoft.Client.Views.Utilisateurs;

/// <summary>Code-behind limité au presse-papiers (TopLevel.Clipboard, dépendance
/// de plateforme — 2026-10-06, §62, même séparation que UtilisateursNouveauView).</summary>
public partial class UtilisateursFicheView : UserControl
{
    public UtilisateursFicheView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private async void SurClicCopierMotDePasse(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not UtilisateursFicheViewModel viewModel || viewModel.MotDePasseGenere is not { } motDePasse) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel?.Clipboard is null) return;

        using var donnees = new DataTransfer();
        donnees.Add(DataTransferItem.CreateText(motDePasse));
        await topLevel.Clipboard.SetDataAsync(donnees);
        viewModel.SignalerMotDePasseCopie();
    }
}
