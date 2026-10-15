using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Parametres;

/// <summary>Statuts des élèves et des enseignants (Paramètres &gt; Académique, RAPPORT.md §96) : un seul composant pour les deux.
/// Son DataContext est un <c>StatutsElevesViewModel</c> ou un <c>StatutsEnseignantsViewModel</c>.</summary>
public partial class ReferentielStatutsView : UserControl
{
    public ReferentielStatutsView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
