using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.ViewModels.Matieres;

namespace GenieSoft.Client.Views.Matieres;

public partial class MatieresListeView : UserControl
{
    public MatieresListeView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Chip "Cycle : Collège" (matieres.html:100). Chip.Retire est un
    /// évènement .NET ordinaire (Controls/Chip.cs), pas un ICommand : le
    /// relais vers MatieresListeViewModel.RetirerFiltreCycleCommand se fait
    /// donc ici, même patron qu'EnseignantsListeView.axaml.cs.</summary>
    private void SurRetraitFiltreCycle(object? sender, RoutedEventArgs e)
        => (DataContext as MatieresListeViewModel)?.RetirerFiltreCycleCommand.Execute(null);
}
