using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Parametres;

/// <summary>Section « Périodes » de Paramètres &gt; Frais de scolarité (RAPPORT.md §100, Phase 1). Son DataContext est
/// <see cref="ViewModels.Parametres.PeriodesFraisViewModel"/>.</summary>
public partial class PeriodesFraisView : UserControl
{
    public PeriodesFraisView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
