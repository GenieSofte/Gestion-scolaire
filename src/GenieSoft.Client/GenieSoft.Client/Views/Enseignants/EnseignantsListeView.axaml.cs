using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.ViewModels.Enseignants;

namespace GenieSoft.Client.Views.Enseignants;

public partial class EnseignantsListeView : UserControl
{
    public EnseignantsListeView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Chip "Statut : Titulaire" (enseignants.html:100). Chip.Retire
    /// est un évènement .NET ordinaire (Controls/Chip.cs), pas un ICommand :
    /// le relais vers EnseignantsListeViewModel.RetirerFiltreStatutCommand se
    /// fait donc ici, même patron qu'ElevesListeView.axaml.cs.</summary>
    private void SurRetraitFiltreStatut(object? sender, RoutedEventArgs e)
        => (DataContext as EnseignantsListeViewModel)?.RetirerFiltreStatutCommand.Execute(null);
}
