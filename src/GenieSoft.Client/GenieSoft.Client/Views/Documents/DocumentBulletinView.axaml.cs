using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Documents;

/// <summary>La page A4 d'un bulletin (RAPPORT.md §116), dessinée d'après la maquette validée
/// <c>PLAN/Bulletin/maquettes/maquette-college-lycee.png</c>. Son contexte est un <see cref="ViewModels.Documents.DocumentBulletin"/>.</summary>
public partial class DocumentBulletinView : UserControl
{
    public DocumentBulletinView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
