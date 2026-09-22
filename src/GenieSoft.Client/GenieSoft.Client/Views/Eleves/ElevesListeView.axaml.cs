using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.Views.Eleves;

public partial class ElevesListeView : UserControl
{
    public ElevesListeView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Chip "Filtré par classe : X" (2026-09-20, bandeau de
    /// ContexteFiltreClasseEleves). Chip.Retire est un évènement .NET
    /// ordinaire (Controls/Chip.cs), pas un ICommand : le relais vers
    /// ElevesListeViewModel.RetirerFiltreClasseCommand se fait donc ici,
    /// même patron qu'EnseignantsListeView.axaml.cs pour sa chip de statut
    /// (aujourd'hui retirée, remplacée par le filtre segmenté réel).</summary>
    private void SurRetraitFiltreClasse(object? sender, RoutedEventArgs e)
        => (DataContext as ElevesListeViewModel)?.RetirerFiltreClasseCommand.Execute(null);
}
