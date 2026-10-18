using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.ViewModels;

namespace GenieSoft.Client.Views;

/// <summary>Code-behind limité à la mesure de la largeur (RAPPORT.md §108) : sous 1000 px les cartes de chiffres passent par deux (leur détail serait coupé), sous 760 px les panneaux
/// s'empilent, sous 520 px les cartes passent sur une seule colonne. Même seuil de 760 px que la Fiche Enseignant et la Fiche Élève.</summary>
public partial class TableauDeBordEnseignantView : UserControl
{
    internal const double LargeurCompacteMax = 760;
    internal const double LargeurMoyenneMax = 1000;
    internal const double LargeurTresEtroiteMax = 520;

    public TableauDeBordEnseignantView()
    {
        InitializeComponent();
        SizeChanged += (_, e) => MettreAJourModes(e.NewSize.Width);
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private void MettreAJourModes(double largeur)
    {
        if (DataContext is TableauDeBordEnseignantViewModel viewModel && largeur > 0)
        {
            viewModel.EstCompact = largeur < LargeurCompacteMax;
            viewModel.EstMoyen = largeur < LargeurMoyenneMax;
            viewModel.EstTresEtroit = largeur < LargeurTresEtroiteMax;
        }
    }
}
