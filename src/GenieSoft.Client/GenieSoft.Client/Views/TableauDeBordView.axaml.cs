using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.ViewModels;

namespace GenieSoft.Client.Views;

/// <summary>Travail 15 : la largeur DISPONIBLE (hors barre latérale) choisit la disposition — 4 cartes, 2×2 ou 1 ; deux colonnes ou une.</summary>
public partial class TableauDeBordView : UserControl
{
    internal const double LargeurMoyenneMax = 1100;   // en dessous : cartes en 2×2
    internal const double LargeurCompacteMax = 760;   // en dessous : graphiques et listes l'un sous l'autre
    internal const double LargeurTresEtroiteMax = 520; // en dessous : une carte par ligne

    public TableauDeBordView()
    {
        InitializeComponent();
        SizeChanged += (_, e) => MettreAJourModes(e.NewSize.Width);
    }

    private void MettreAJourModes(double largeur)
    {
        if (DataContext is not TableauDeBordViewModel vm) return;
        vm.EstMoyen = largeur < LargeurMoyenneMax;
        vm.EstCompact = largeur < LargeurCompacteMax;
        vm.EstTresEtroit = largeur < LargeurTresEtroiteMax;
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
