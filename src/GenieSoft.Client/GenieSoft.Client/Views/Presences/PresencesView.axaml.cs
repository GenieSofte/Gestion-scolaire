using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.ViewModels.Presences;

namespace GenieSoft.Client.Views.Presences;

public partial class PresencesView : UserControl
{
    public PresencesView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Chip "Justification : En attente" (presences.html:303).
    /// Chip.Retire est un évènement .NET ordinaire (Controls/Chip.cs), pas un
    /// ICommand : le relais vers PresencesViewModel.RetirerFiltreJustificationCommand
    /// se fait donc ici, même patron qu'UtilisateursListeView.axaml.cs.</summary>
    private void SurRetraitFiltreJustification(object? sender, RoutedEventArgs e)
        => (DataContext as PresencesViewModel)?.RetirerFiltreJustificationCommand.Execute(null);
}
