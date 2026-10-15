using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GenieSoft.Client.ViewModels.Parametres;

namespace GenieSoft.Client.Views.Parametres;

/// <summary>Écran Paramètres. L'onglet Identité a ses propres vues (<see cref="ParametresIdentiteView"/>,
/// <see cref="ParametresDecisionsView"/>) : le sélecteur de fichiers du logo vit désormais dans la première.
/// Le seul code propre à cette vue est la bascule en mise en page compacte d'après sa largeur réelle.</summary>
public partial class ParametresView : UserControl
{
    /// <summary>Au-dessous de cette largeur, la navigation latérale fixe (220 px) + l'écart (24 px) laisseraient moins
    /// de ~500 px au contenu : elle devient une barre horizontale. Seuil en pixels indépendants de la densité.</summary>
    internal const double LargeurCompacteMax = 760;

    public ParametresView()
    {
        InitializeComponent();
        SizeChanged += (_, e) => MettreAJourModeCompact(e.NewSize.Width);
        DataContextChanged += (_, _) => AbonnerAuViewModel();
        Loaded += (_, _) => AmenerOngletActifEnVue();
    }

    private ParametresViewModel? _abonne;

    private void AbonnerAuViewModel()
    {
        if (_abonne is not null)
        {
            _abonne.PropertyChanged -= SurChangementViewModel;
        }

        _abonne = DataContext as ParametresViewModel;
        if (_abonne is not null)
        {
            _abonne.PropertyChanged += SurChangementViewModel;
        }
    }

    private void SurChangementViewModel(object? expediteur, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ParametresViewModel.OngletCle) or nameof(ParametresViewModel.EstCompact))
        {
            AmenerOngletActifEnVue();
        }
    }

    /// <summary>Sur écran étroit, la navigation est une barre horizontale défilante : l'onglet actif (« Compte et sécurité », arrivé par « Mon profil » ou au retour du Journal d'audit)
    /// n'était pas ramené dans la zone visible — on ne voyait pas où l'on était (RAPPORT.md §102). Différé après la mise en page : le bouton n'a pas de position avant.</summary>
    private void AmenerOngletActifEnVue() => Dispatcher.UIThread.Post(() =>
    {
        var barre = this.FindControl<ScrollViewer>("BarreOngletsCompacte");
        barre?.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Classes.Contains("selected"))?.BringIntoView();
    }, DispatcherPriority.Loaded);

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    private void MettreAJourModeCompact(double largeur)
    {
        if (DataContext is ParametresViewModel viewModel && largeur > 0)
        {
            viewModel.EstCompact = largeur < LargeurCompacteMax;
        }
    }
}
