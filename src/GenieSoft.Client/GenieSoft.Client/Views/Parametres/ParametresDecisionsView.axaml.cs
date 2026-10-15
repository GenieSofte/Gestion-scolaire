using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Parametres;

/// <summary>Carte « Décisions définitives » de l'onglet Identité (RAPPORT.md §93). Son DataContext est un
/// <see cref="GenieSoft.Client.ViewModels.Parametres.ParametresStructureViewModel"/>. Aucune logique ici : tout passe
/// par le ViewModel et l'assistant d'activation.</summary>
public partial class ParametresDecisionsView : UserControl
{
    public ParametresDecisionsView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
