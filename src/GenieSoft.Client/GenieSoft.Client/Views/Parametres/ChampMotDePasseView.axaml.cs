using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Parametres;

/// <summary>Champ de mot de passe réutilisable (RAPPORT.md §102, lot 1A) : voir son gabarit. Quatre propriétés liées par l'hôte (libellé, valeur, erreur, aide) ; l'état « affiché en clair » est propre au champ.</summary>
public partial class ChampMotDePasseView : UserControl
{
    public static readonly StyledProperty<string?> LibelleProperty = AvaloniaProperty.Register<ChampMotDePasseView, string?>(nameof(Libelle));

    public static readonly StyledProperty<string> ValeurProperty =
        AvaloniaProperty.Register<ChampMotDePasseView, string>(nameof(Valeur), string.Empty, defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string?> ErreurProperty = AvaloniaProperty.Register<ChampMotDePasseView, string?>(nameof(Erreur));

    public static readonly StyledProperty<string?> AideProperty = AvaloniaProperty.Register<ChampMotDePasseView, string?>(nameof(Aide));

    public static readonly StyledProperty<bool> EstVisibleProperty = AvaloniaProperty.Register<ChampMotDePasseView, bool>(nameof(EstVisible));

    public ChampMotDePasseView() => InitializeComponent();

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);

    public string? Libelle
    {
        get => GetValue(LibelleProperty);
        set => SetValue(LibelleProperty, value);
    }

    public string Valeur
    {
        get => GetValue(ValeurProperty);
        set => SetValue(ValeurProperty, value);
    }

    public string? Erreur
    {
        get => GetValue(ErreurProperty);
        set => SetValue(ErreurProperty, value);
    }

    public string? Aide
    {
        get => GetValue(AideProperty);
        set => SetValue(AideProperty, value);
    }

    /// <summary>Vrai quand le mot de passe est affiché en clair.</summary>
    public bool EstVisible
    {
        get => GetValue(EstVisibleProperty);
        set => SetValue(EstVisibleProperty, value);
    }

    private void SurBasculerVisibilite(object? sender, RoutedEventArgs e) => EstVisible = !EstVisible;
}
