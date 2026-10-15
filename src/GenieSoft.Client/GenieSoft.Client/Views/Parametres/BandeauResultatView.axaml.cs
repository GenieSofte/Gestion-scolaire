using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Parametres;

/// <summary>Bandeau de résultat commun aux sections de Paramètres &gt; Académique (RAPPORT.md §96). Son DataContext est la section qui l'héberge.</summary>
public partial class BandeauResultatView : UserControl
{
    public BandeauResultatView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
