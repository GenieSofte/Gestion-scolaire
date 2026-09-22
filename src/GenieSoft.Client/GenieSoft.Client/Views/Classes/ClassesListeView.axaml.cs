using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using GenieSoft.Client.ViewModels.Classes;

namespace GenieSoft.Client.Views.Classes;

public partial class ClassesListeView : UserControl
{
    public ClassesListeView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    /// <summary>Ouvre le volet de consultation au clic sur une carte (Border
    /// racine du DataTemplate GabaritCarteClasse, ClassesListeView.axaml).
    /// Un ItemsControl n'a pas de SelectedItem/ICommandSource comme une
    /// ListBox — ce relais en code-behind est donc nécessaire, même patron
    /// déjà utilisé dans ce projet pour relayer un évènement .NET ordinaire
    /// vers le ViewModel. Les clics sur les boutons imbriqués (menu "…",
    /// "Voir la classe") ne remontent jamais jusqu'ici : Button marque
    /// PointerPressed Handled=true en interne, ce qui arrête la remontée
    /// avant ce gestionnaire posé sur le Border racine, plus haut dans
    /// l'arbre visuel.</summary>
    private void SurClicCarte(object? sender, PointerPressedEventArgs e)
    {
        if ((sender as Border)?.DataContext is not ClasseCarte carte) return;
        if (DataContext is not ClassesListeViewModel vm) return;
        vm.CarteConsultee = carte;
    }
}
