using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.Controls;
using GenieSoft.Client.ViewModels.JournalAudit;

namespace GenieSoft.Client.Views.JournalAudit;

/// <summary>Journal d'audit (RAPPORT.md §102, lot 1C). Le seul code propre à la vue : trois relais d'évènements .NET ordinaires (le fil d'Ariane et la croix d'une pastille ne sont pas des
/// ICommand) et la bascule en cartes d'après la largeur RÉELLE disponible.</summary>
public partial class JournalAuditView : UserControl
{
    /// <summary>Au-dessous de cette largeur, le tableau (160 + 210 + 180 + 150 px de colonnes fixes, plus un « Détail » d'au moins 200 px) ne tient plus : une carte par entrée.
    /// Mesurée sur la vue elle-même, donc sur la place laissée par la barre latérale, pas sur la fenêtre.</summary>
    internal const double LargeurCompacteMax = 920;

    public JournalAuditView()
    {
        InitializeComponent();
        SizeChanged += (_, e) => MettreAJourModeCompact(e.NewSize.Width);
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private void MettreAJourModeCompact(double largeur)
    {
        if (DataContext is JournalAuditViewModel viewModel && largeur > 0)
        {
            viewModel.EstCompact = largeur < LargeurCompacteMax;
        }
    }

    /// <summary>Le maillon « Paramètres » du fil d'Ariane (le seul maillon non courant) : même effet que « Retour aux paramètres ».</summary>
    private void SurMaillonClique(object? sender, BreadcrumbItem e)
        => (DataContext as JournalAuditViewModel)?.RetourCommand.Execute(null);

    /// <summary>La croix d'une pastille de filtre (Chip.Retire est un évènement .NET ordinaire, pas un ICommand) : retire CE filtre-là.</summary>
    private void SurRetraitFiltre(object? sender, RoutedEventArgs e)
    {
        if (sender is Chip { DataContext: FiltreActifJournal filtre } && DataContext is JournalAuditViewModel viewModel)
        {
            viewModel.RetirerFiltreCommand.Execute(filtre.Cle);
        }
    }
}
