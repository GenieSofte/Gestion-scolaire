using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Documents;

/// <summary>La page A4 d'un bulletin du modèle « Formation professionnelle » (RAPPORT.md §119), dessinée d'après la maquette validée
/// <c>PLAN/Bulletin/maquettes/maquette-formation-pro.png</c>. Son contexte est un <see cref="ViewModels.Documents.DocumentBulletin"/>
/// dont la disposition est <see cref="GenieSoft.Domain.Bulletins.DispositionBulletin.Professionnelle"/>.</summary>
public partial class DocumentBulletinProView : PageBulletinAdaptative
{
    public DocumentBulletinProView()
    {
        InitializeComponent();
        PreparerAdaptation(new Thickness(8.3, 4.6));
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
