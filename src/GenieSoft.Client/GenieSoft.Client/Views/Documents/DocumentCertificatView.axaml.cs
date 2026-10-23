using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Documents;

/// <summary>La page du certificat de scolarité (Point 14.4, RAPPORT.md §124) : la même à l'écran, dans le PDF et (refaite en tableaux) dans le Word.
/// Son contexte est un <see cref="ViewModels.Documents.DocumentCertificat"/>.</summary>
public partial class DocumentCertificatView : UserControl
{
    public DocumentCertificatView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
