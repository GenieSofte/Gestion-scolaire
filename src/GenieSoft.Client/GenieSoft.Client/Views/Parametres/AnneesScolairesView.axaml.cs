using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Parametres;

/// <summary>Section « Années scolaires » de Paramètres &gt; Académique (RAPPORT.md §96). Son DataContext est un <c>AnneesScolairesViewModel</c>.</summary>
public partial class AnneesScolairesView : UserControl
{
    public AnneesScolairesView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
