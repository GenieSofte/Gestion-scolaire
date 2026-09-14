using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.Controls;
using GenieSoft.Client.ViewModels.Parametres;

namespace GenieSoft.Client.Views.Parametres;

public partial class ParametresView : UserControl
{
    public ParametresView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Chip d'un type d'évaluation personnalisé (parametres.html:266-273,
    /// onglet Académique, brief H2). Chip.Retire est un évènement .NET
    /// ordinaire (Controls/Chip.cs), pas un ICommand : même patron de relais
    /// que tous les Chip.Retire précédents du projet (PresencesView,
    /// UtilisateursListeView, etc.) — MAIS ce Chip.Retire est le PREMIER du
    /// projet à retirer un élément d'une VRAIE collection dynamique
    /// (ParametresViewModel.TypesEvaluation, un ObservableCollection qui
    /// grandit/rétrécit) plutôt que de simplement masquer un filtre fixe via
    /// IsVisible=False (le patron de TOUS les Chip.Retire précédents, un
    /// seul chip toujours présent dans l'arbre visuel). Futurs écrans avec le
    /// même besoin : chercher "SurRetraitTypeEvaluation" comme référence.</summary>
    private void SurRetraitTypeEvaluation(object? sender, RoutedEventArgs e)
    {
        if (sender is Chip { DataContext: TypeEvaluationLigne ligne } && DataContext is ParametresViewModel vm)
        {
            vm.RetirerTypeEvaluation(ligne);
        }
    }
}
