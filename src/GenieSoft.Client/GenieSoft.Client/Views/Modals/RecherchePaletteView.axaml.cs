using Avalonia.Controls;

namespace GenieSoft.Client.Views.Modals;

/// <summary>Focus posé sur le champ de recherche dès l'affichage (Loaded) : contrairement au focus
/// initial générique décliné sur ConfirmationView (coût jugé trop élevé pour un host de modal
/// générique), cette vue gère son PROPRE code-behind — un Focus() direct sur son propre Loaded n'a
/// ni ce coût ni ce risque.</summary>
public partial class RecherchePaletteView : UserControl
{
    public RecherchePaletteView()
    {
        InitializeComponent();
        Loaded += (_, _) => ChampRecherche.Focus();
    }
}
