using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace GenieSoft.Client.Views.Classes;

/// <summary>Saisie des « Matières enseignées » d'une classe, partagée par la création et la
/// modification (voir SelectionMatieresEnseignantsView.axaml).</summary>
public partial class SelectionMatieresEnseignantsView : UserControl
{
    /// <summary>Hauteur au-delà de laquelle la liste des matières défile à l'intérieur de la vue
    /// (la modale « Modifier » la borne ; la page « Nouvelle classe » laisse la page défiler).</summary>
    public static readonly StyledProperty<double> HauteurMaxListeProperty =
        AvaloniaProperty.Register<SelectionMatieresEnseignantsView, double>(nameof(HauteurMaxListe), double.PositiveInfinity);

    public double HauteurMaxListe
    {
        get => GetValue(HauteurMaxListeProperty);
        set => SetValue(HauteurMaxListeProperty, value);
    }

    /// <summary>Largeur sous laquelle chaque ligne s'empile : la matière au-dessus, la liste des
    /// enseignants dessous, pleine largeur. Au-delà, elles sont côte à côte.</summary>
    private const double LargeurEmpilement = 520;

    public SelectionMatieresEnseignantsView() => InitializeComponent();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == BoundsProperty)
        {
            Classes.Set("etroit", Bounds.Width < LargeurEmpilement);
        }
    }

    private void InitializeComponent() => AvaloniaXamlLoader.Load(this);
}
