using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Parametres;

/// <summary>Section « Types de frais » de Paramètres &gt; Frais de scolarité (RAPPORT.md §100, Phase 1). Son DataContext est
/// <see cref="ViewModels.Parametres.TypesFraisViewModel"/>.</summary>
public partial class TypesFraisView : UserControl
{
    public TypesFraisView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
