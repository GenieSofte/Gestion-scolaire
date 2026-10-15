using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Parametres;

/// <summary>Section « Tarifs » de Paramètres &gt; Frais de scolarité (RAPPORT.md §100, Phase 1) : la matrice niveaux × types de frais pour la période choisie,
/// ou une carte par niveau sur un écran étroit. Son DataContext est <see cref="ViewModels.Parametres.TarifsViewModel"/>.</summary>
public partial class TarifsView : UserControl
{
    public TarifsView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
