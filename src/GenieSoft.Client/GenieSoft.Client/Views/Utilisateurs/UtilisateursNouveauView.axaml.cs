using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.Controls;
using GenieSoft.Client.ViewModels.Utilisateurs;

namespace GenieSoft.Client.Views.Utilisateurs;

/// <summary>Code-behind limité aux deux dépendances de plateforme du
/// 2026-10-06 (RAPPORT.md §62) : le relais du fil d'Ariane (même séparation
/// que MatieresNouveauView) et le presse-papiers (TopLevel.Clipboard, même
/// séparation que StorageProvider pour Statistiques/Matières).</summary>
public partial class UtilisateursNouveauView : UserControl
{
    public UtilisateursNouveauView()
    {
        InitializeComponent();

        if (this.FindControl<Breadcrumb>("FilArianeControle") is { } filAriane)
        {
            filAriane.MaillonClique += (_, _) =>
            {
                if (DataContext is UtilisateursNouveauViewModel viewModel) viewModel.RetournerVersListe();
            };
        }
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private async void SurClicCopierMotDePasse(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not UtilisateursNouveauViewModel viewModel || viewModel.MotDePasseGenere is not { } motDePasse) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel?.Clipboard is null) return;

        // Avalonia 12 : IClipboard n'a plus SetTextAsync(string) — l'API
        // générique SetDataAsync(IAsyncDataTransfer) le remplace.
        using var donnees = new DataTransfer();
        donnees.Add(DataTransferItem.CreateText(motDePasse));
        await topLevel.Clipboard.SetDataAsync(donnees);
        viewModel.SignalerMotDePasseCopie();
    }

    private async void SurClicCopierIdentifiant(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not UtilisateursNouveauViewModel viewModel || viewModel.IdentifiantCree is not { } identifiant) return;
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel?.Clipboard is null) return;

        using var donnees = new DataTransfer();
        donnees.Add(DataTransferItem.CreateText(identifiant));
        await topLevel.Clipboard.SetDataAsync(donnees);
        viewModel.SignalerIdentifiantCopie();
    }
}
