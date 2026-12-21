using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.VisualTree;
using System.Linq;
using GenieSoft.Client.ViewModels.Documents;

namespace GenieSoft.Client.Views.Documents;

/// <summary>
/// Page A4 d'un bulletin qui s'adapte au nombre de matières, sans ligne vide (RAPPORT.md §244). Deux étages :
/// <list type="number">
/// <item>Selon le seul nombre de matières (le même pour toute la classe) : peu de matières, l'en-tête, le logo, les blocs et le cadre du
/// chef grandissent un peu ; beaucoup, le cadre du chef se resserre un peu. Le bas de page reste donc au même endroit d'un élève à
/// l'autre (RAPPORT.md §238).</item>
/// <item>Le reste, qui varie d'un élève à l'autre (une appréciation sur deux lignes), est pris par l'aération des lignes du tableau et
/// l'espace entre les grilles, cherchés pour que la page soit pleine, sans jamais dépasser la feuille.</item>
/// </list>
/// Éléments nommés attendus : Racine, EnTete, ZoneLogo, CorpsChef (ou BlocChef) ; CorpsBlocs facultatif.
/// </summary>
public class PageBulletinAdaptative : UserControl
{
    public const double HauteurPage = 1123;

    /// <summary>Hauteur visée : 3 px sous la feuille, pour que les arrondis du placement ne poussent jamais le pied.</summary>
    private const double Cible = HauteurPage - 3;

    public static readonly StyledProperty<Thickness> MargeCelluleProperty =
        AvaloniaProperty.Register<PageBulletinAdaptative, Thickness>(nameof(MargeCellule));

    /// <summary>Marge des cellules des matières, liée par le style « td » de la page.</summary>
    public Thickness MargeCellule
    {
        get => GetValue(MargeCelluleProperty);
        set => SetValue(MargeCelluleProperty, value);
    }

    private Thickness _margeBase;
    private Elements? _elements;

    private sealed record Elements(Grid Racine, Border EnTete, Control Logo, Control Chef, Control? Blocs,
        double Espacement, double BasEnTete, double TailleLogo, double HauteurChef);

    /// <summary>À appeler après InitializeComponent, avec la marge de cellule de la maquette.</summary>
    protected void PreparerAdaptation(Thickness margeCellule)
    {
        _margeBase = margeCellule;
        MargeCellule = margeCellule;
        var racine = this.FindControl<Grid>("Racine");
        var enTete = this.FindControl<Border>("EnTete");
        var logo = this.FindControl<Control>("ZoneLogo");
        var chef = this.FindControl<Control>("CorpsChef") ?? this.FindControl<Control>("BlocChef"); // pro : le cadre entier a une hauteur fixe
        if (racine is null || enTete is null || logo is null || chef is null) return;
        _elements = new Elements(racine, enTete, logo, chef, this.FindControl<Control>("CorpsBlocs"),
            racine.RowSpacing, enTete.Padding.Bottom, logo.Width, chef.Height);
    }

    /// <summary>Croissance de l'en-tête, des blocs et du cadre du chef : 1,6 à 4 matières, 0 dès 13 (maquette validée).</summary>
    public static double Croissance(int matieres) => Math.Clamp((13 - matieres) / 5.5, 0, 1.6);

    /// <summary>Resserrement du cadre du chef au-delà de 13 matières : jusqu'à 1 (−30 px) à 19 matières.</summary>
    public static double Resserrement(int matieres) => Math.Clamp((matieres - 13) / 6.0, 0, 1);

    protected override Size MeasureOverride(Size availableSize)
    {
        if (_elements is not { } e || DataContext is not DocumentBulletin document) return base.MeasureOverride(availableSize);

        var n = document.Tableau.Lignes.Count;
        var m = Croissance(n);
        e.Logo.Width = e.Logo.Height = e.TailleLogo + 12 * m;
        var p = e.EnTete.Padding;
        e.EnTete.Padding = new Thickness(p.Left, p.Top, p.Right, e.BasEnTete + 6 * m);
        e.Chef.Height = e.HauteurChef + 24 * m - 30 * Resserrement(n);
        if (e.Blocs is { } blocs)
        {
            blocs.MinHeight = 0;
            Mesurer(availableSize.WithHeight(double.PositiveInfinity));
            blocs.MinHeight = blocs.DesiredSize.Height + 30 * m;
        }

        // Plus grande aération qui tient dans la feuille : dichotomie sur s ∈ [−1 ; 2,5].
        double bas = -1, haut = 2.5;
        if (Hauteur(haut) > Cible)
        {
            for (var i = 0; i < 16; i++)
            {
                var s = (bas + haut) / 2;
                if (Hauteur(s) > Cible) haut = s; else bas = s;
            }

            Appliquer(bas);
        }
        else
        {
            // Même aérée au maximum, la page n'est pas pleine (peu de matières) : le reste agrandit le cadre du chef plutôt que de laisser un trou.
            Appliquer(haut);
            e.Chef.Height += Math.Max(0, Cible - Mesurer(availableSize.WithHeight(double.PositiveInfinity)).Height);
        }

        return Mesurer(availableSize);

        double Hauteur(double s)
        {
            Appliquer(s);
            return Mesurer(availableSize.WithHeight(double.PositiveInfinity)).Height;
        }

        // Avalonia garde la mesure des parents en cache : une marge de cellule changée ne remonte pas d'elle-même jusqu'ici.
        Size Mesurer(Size taille)
        {
            foreach (var c in this.GetVisualDescendants().OfType<Layoutable>()) c.InvalidateMeasure();
            return base.MeasureOverride(taille);
        }

        void Appliquer(double s)
        {
            var v = Math.Max(1.8, _margeBase.Top + 3 * s);
            MargeCellule = new Thickness(_margeBase.Left, v, _margeBase.Right, v);
            e.Racine.RowSpacing = Math.Max(5, e.Espacement + 5 * s);
        }
    }
}
