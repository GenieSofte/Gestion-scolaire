using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.ViewModels.Utilisateurs;

namespace GenieSoft.Client.Views.Utilisateurs;

public partial class UtilisateursListeView : UserControl
{
    public UtilisateursListeView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Chip "Statut : Actif" (utilisateurs.html:100). Chip.Retire est
    /// un évènement .NET ordinaire (Controls/Chip.cs), pas un ICommand : le
    /// relais vers UtilisateursListeViewModel.RetirerFiltreStatutCommand se
    /// fait donc ici, même patron que MatieresListeView.axaml.cs.</summary>
    private void SurRetraitFiltreStatut(object? sender, RoutedEventArgs e)
        => (DataContext as UtilisateursListeViewModel)?.RetirerFiltreStatutCommand.Execute(null);
}
