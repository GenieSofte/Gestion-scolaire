using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Parametres;

/// <summary>Onglet « Compte et sécurité » de Paramètres (RAPPORT.md §102) : quatre blocs — compte, mot de passe, postes, aperçu du journal. Son DataContext est
/// <see cref="ViewModels.Parametres.ParametresSecuriteViewModel"/>. Aucun code propre : tout vit dans les ViewModels.</summary>
public partial class ParametresSecuriteView : UserControl
{
    public ParametresSecuriteView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
