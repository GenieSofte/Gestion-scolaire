using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Parametres;

/// <summary>Section « Niveaux et filières » de Paramètres &gt; Académique (RAPPORT.md §96). Son DataContext est un <c>NiveauxFilieresViewModel</c>.</summary>
public partial class NiveauxFilieresView : UserControl
{
    public NiveauxFilieresView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
