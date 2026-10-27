using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Documents;

/// <summary>La carte d'identité scolaire au format CR80 (RAPPORT.md §127.6, lot 2) : la même à l'écran, dans le PDF et dans l'image.
/// Son contexte est un <see cref="ViewModels.Documents.DocumentCarteScolaire"/>.</summary>
public partial class DocumentCarteScolaireView : UserControl
{
    public DocumentCarteScolaireView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
