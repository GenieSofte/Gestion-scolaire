using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Documents;

/// <summary>La page du reçu de paiement (Point 14.5, RAPPORT.md §124) : la même à l'écran, dans le PDF et (refaite en tableaux) dans le Word.
/// Son contexte est un <see cref="ViewModels.Documents.DocumentRecu"/>.</summary>
public partial class DocumentRecuView : UserControl
{
    public DocumentRecuView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
