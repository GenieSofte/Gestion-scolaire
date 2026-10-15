using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Parametres;

/// <summary>Onglet « Académique » de Paramètres : barre de sous-onglets et six sections (RAPPORT.md §96, Phase 1).
/// Son DataContext est un <c>ParametresAcademiqueViewModel</c>.</summary>
public partial class ParametresAcademiqueView : UserControl
{
    public ParametresAcademiqueView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
