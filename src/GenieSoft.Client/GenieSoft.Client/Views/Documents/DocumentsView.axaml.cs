using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.ViewModels.Documents;

namespace GenieSoft.Client.Views.Documents;

public partial class DocumentsView : UserControl
{
    public DocumentsView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Chip "Type : Reçu" (documents.html:97). Chip.Retire est un
    /// évènement .NET ordinaire (Controls/Chip.cs), pas un ICommand : le
    /// relais vers DocumentsViewModel.RetirerFiltreTypeCommand se fait donc
    /// ici, même patron que MatieresListeView.axaml.cs.</summary>
    private void SurRetraitFiltreType(object? sender, RoutedEventArgs e)
        => (DataContext as DocumentsViewModel)?.RetirerFiltreTypeCommand.Execute(null);
}
