using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Parametres;

/// <summary>Onglet « Frais de scolarité » de Paramètres (RAPPORT.md §100, Phase 1) : barre de sous-sections (Tarifs, Types de frais, Périodes) et la section
/// choisie. Son DataContext est <see cref="ViewModels.Parametres.ParametresFraisViewModel"/>.</summary>
public partial class ParametresFraisView : UserControl
{
    public ParametresFraisView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
