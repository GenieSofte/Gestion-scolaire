using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.Views.Eleves;

public partial class ElevesListeView : UserControl
{
    public ElevesListeView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Chip "Cycle : Secondaire" (eleves.html:104). Chip.Retire est
    /// un évènement .NET ordinaire (Controls/Chip.cs), pas un ICommand : le
    /// relais vers ElevesListeViewModel.RetirerFiltreCycleCommand se fait
    /// donc ici, exactement comme AppShell relaie ses propres évènements de
    /// navigation à qui s'y abonne.</summary>
    private void SurRetraitFiltreCycle(object? sender, RoutedEventArgs e)
        => (DataContext as ElevesListeViewModel)?.RetirerFiltreCycleCommand.Execute(null);

    /// <summary>Chip "Statut : Actif" (eleves.html:105), même relais.</summary>
    private void SurRetraitFiltreStatut(object? sender, RoutedEventArgs e)
        => (DataContext as ElevesListeViewModel)?.RetirerFiltreStatutCommand.Execute(null);
}
