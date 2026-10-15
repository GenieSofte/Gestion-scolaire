using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Parametres;

/// <summary>Section « Règles » de Paramètres &gt; Académique (RAPPORT.md §96). Son DataContext est un <c>ReglesAcademiquesViewModel</c> ;
/// la barre d'enregistrement vit dans <c>ParametresView</c> (collée en bas de l'écran).</summary>
public partial class ReglesAcademiquesView : UserControl
{
    public ReglesAcademiquesView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
