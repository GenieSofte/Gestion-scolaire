using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.ViewModels.Finances;

namespace GenieSoft.Client.Views.Finances;

public partial class FinancesView : UserControl
{
    public FinancesView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Chip "Statut : En retard" (finances.html:118). Chip.Retire
    /// est un évènement .NET ordinaire (Controls/Chip.cs), pas un ICommand :
    /// le relais vers FinancesViewModel.RetirerFiltreStatutCommand se fait
    /// donc ici, exactement comme ElevesListeView.axaml.cs.</summary>
    private void SurRetraitFiltreStatut(object? sender, RoutedEventArgs e)
        => (DataContext as FinancesViewModel)?.RetirerFiltreStatutCommand.Execute(null);
}
