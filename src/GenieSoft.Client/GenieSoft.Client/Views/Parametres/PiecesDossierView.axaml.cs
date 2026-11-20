using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Parametres;

/// <summary>Section « Pièces du dossier » de Paramètres › Académique (RAPPORT.md §159). Son DataContext est un <c>PiecesDossierViewModel</c>.</summary>
public partial class PiecesDossierView : UserControl
{
    public PiecesDossierView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
