using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;

namespace GenieSoft.Client.Controls;

/// <summary>
/// Petite aire+courbe+points (design-system.css:390-401,
/// tableau-de-bord.html:135-147) — nommée "MiniCourbe" plutôt que le
/// "LineChart" du CSS source (.line-chart) : vérification faite du contenu
/// réel de Controls/ avant de choisir (Badge, Banner, Breadcrumb, Chip,
/// EmptyState, Field, GrilleFormulaire, Icon, LimitState, PageHeader,
/// Skeleton, Spinner — un seul nom français, GrilleFormulaire, contre onze
/// anglais), la majorité penche donc plutôt vers l'anglais que le français.
/// "MiniCourbe" est néanmoins retenu tel quel : c'est le nom de fichier que
/// le brief de cette tâche fixe explicitement dans sa liste "Fichiers à
/// créer" (pas seulement une suggestion) et un nom anglais alternatif
/// ("LineChart", "Sparkline"...) désignerait un fichier différent de celui
/// que le brief demande — voir le rapport de tâche pour la discussion
/// complète de cet écart apparent entre les deux sections du brief.
///
/// Phase F6 (statistiques.html) : ce contrôle apprend à tracer une 2e série
/// OPTIONNELLE (<see cref="PointsSecondaires"/>), reproduisant
/// .line-chart-line--secondary/.line-chart-dot--secondary
/// (design-system.css:397/400-401) — documentées dès l'origine comme classes
/// PARTAGÉES du design system (§8) mais jamais consommées avant ce 2e écran.
/// La série secondaire n'a JAMAIS d'aire (le SVG source de statistiques.html
/// ne porte qu'un seul &lt;path class="line-chart-area"&gt;, la 2e série
/// n'étant qu'une &lt;polyline&gt;+des &lt;circle&gt;) : seules
/// <see cref="CreerLigne"/>/<see cref="CreerPoint"/> sont réutilisées avec un
/// paramètre de couleur (InfoBrush au lieu de Sage600Brush), jamais
/// <see cref="CreerAire"/>. PointsSecondaires reste null par défaut : les
/// deux consommateurs déjà en place (TableauDeBordView,
/// PrimitivesGraphiquesDemoView) ne la posent pas et gardent un rendu
/// identique à avant.
///
/// Toutes les coordonnées ci-dessous sont dans le système fixe du viewBox
/// SVG source (520×170, déjà pré-calculées par la maquette) : ce contrôle ne
/// recalcule aucune échelle, il rejoue les points tels quels sur un Canvas de
/// taille fixe identique — à charge de la vue hôte de l'entourer d'un
/// Viewbox Avalonia natif si un redimensionnement est nécessaire (YAGNI : pas
/// d'échelle générique, voir le commentaire de tête du brief de tâche).
///
/// L'aire et la ligne dépendent de TOUS les points à la fois (la géométrie
/// d'aire referme le tracé par un retour en base de chaque extrémité) : ça ne
/// peut pas se faire par un binding simple dans un gabarit XAML, donc
/// construit en code-behind à chaque changement de <see cref="Points"/> —
/// même raison et même mécanisme (OnApplyTemplate + reconstruction d'un
/// PART_ hôte) que <see cref="Breadcrumb"/>, pas le calcul cumulatif
/// matérialisé en DirectProperty de <see cref="Donut"/> : ici rien de ce qui
/// est recalculé n'a besoin d'être bindable depuis l'extérieur du gabarit,
/// contrairement aux segments du donut qu'un ItemsControl doit consommer.
/// </summary>
public class MiniCourbe : TemplatedControl
{
    /// <summary>Largeur du viewBox source — littéral, pas un jeton du design
    /// system : propre à ce graphique précis, comme le 520 de
    /// tableau-de-bord.html:139. La hauteur (170) n'a, elle, pas besoin
    /// d'exister ici : aucun calcul de ce fichier n'en a besoin, seul le
    /// gabarit (Resources/Controls/MiniCourbe.axaml) fixe la taille du
    /// Canvas, littéralement, aux deux dimensions du viewBox.</summary>
    private const double Largeur = 520;

    /// <summary>Ordonnée de la ligne de base (:140, line-chart-baseline) —
    /// littéral propre à ce graphique, pas un jeton.</summary>
    private const double BaseY = 130;

    public static readonly StyledProperty<IEnumerable<Point>?> PointsProperty =
        AvaloniaProperty.Register<MiniCourbe, IEnumerable<Point>?>(nameof(Points));

    /// <summary>2e série optionnelle (line-chart-line--secondary /
    /// line-chart-dot--secondary, design-system.css:397/400-401) — voir le
    /// commentaire de tête de la classe. Null par défaut : aucun changement
    /// pour les consommateurs existants.</summary>
    public static readonly StyledProperty<IEnumerable<Point>?> PointsSecondairesProperty =
        AvaloniaProperty.Register<MiniCourbe, IEnumerable<Point>?>(nameof(PointsSecondaires));

    public static readonly StyledProperty<string?> EtiquetteDebutProperty =
        AvaloniaProperty.Register<MiniCourbe, string?>(nameof(EtiquetteDebut));

    public static readonly StyledProperty<string?> EtiquetteFinProperty =
        AvaloniaProperty.Register<MiniCourbe, string?>(nameof(EtiquetteFin));

    private Canvas? _toile;

    public IEnumerable<Point>? Points
    {
        get => GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    /// <summary>2e série optionnelle (ex. courbe BAC de statistiques.html, en
    /// InfoBrush) — voir <see cref="PointsSecondairesProperty"/>.</summary>
    public IEnumerable<Point>? PointsSecondaires
    {
        get => GetValue(PointsSecondairesProperty);
        set => SetValue(PointsSecondairesProperty, value);
    }

    /// <summary>Étiquette sous le premier point (ex. "3 août").</summary>
    public string? EtiquetteDebut
    {
        get => GetValue(EtiquetteDebutProperty);
        set => SetValue(EtiquetteDebutProperty, value);
    }

    /// <summary>Étiquette sous le dernier point (ex. "Aujourd'hui").</summary>
    public string? EtiquetteFin
    {
        get => GetValue(EtiquetteFinProperty);
        set => SetValue(EtiquetteFinProperty, value);
    }

    static MiniCourbe()
    {
        PointsProperty.Changed.AddClassHandler<MiniCourbe>((courbe, _) => courbe.Reconstruire());
        PointsSecondairesProperty.Changed.AddClassHandler<MiniCourbe>((courbe, _) => courbe.Reconstruire());
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _toile = e.NameScope.Find<Canvas>("PART_Toile");
        Reconstruire();
    }

    private void Reconstruire()
    {
        if (_toile is null)
        {
            return;
        }

        _toile.Children.Clear();

        var points = Points?.ToList() ?? [];
        if (points.Count == 0)
        {
            return;
        }

        _toile.Children.Add(CreerLigneDeBase());
        _toile.Children.Add(CreerAire(points));
        _toile.Children.Add(CreerLigne(points, "Sage600Brush"));

        for (var i = 0; i < points.Count; i++)
        {
            _toile.Children.Add(CreerPoint(points[i], estCourant: i == points.Count - 1, "Sage600Brush"));
        }

        // 2e série (Phase F6, statistiques.html:174-177) : MÊME suite
        // ligne+points que la série primaire ci-dessus, réutilisant
        // CreerLigne/CreerPoint avec InfoBrush au lieu de Sage600Brush, mais
        // JAMAIS d'aire (le SVG source n'a qu'un seul <path
        // class="line-chart-area">, voir le commentaire de tête de la
        // classe) — voir le commentaire de tête de la classe.
        var pointsSecondaires = PointsSecondaires?.ToList();
        if (pointsSecondaires is { Count: > 0 })
        {
            _toile.Children.Add(CreerLigne(pointsSecondaires, "InfoBrush"));

            for (var i = 0; i < pointsSecondaires.Count; i++)
            {
                _toile.Children.Add(CreerPoint(pointsSecondaires[i], estCourant: i == pointsSecondaires.Count - 1, "InfoBrush"));
            }
        }
    }

    /// <summary>line-chart-baseline (:140) : trait horizontal LineBrush pleine
    /// largeur, épaisseur 1 écrite en dur dans le CSS (pas un jeton).</summary>
    private static Line CreerLigneDeBase()
    {
        var ligne = new Line
        {
            StartPoint = new Point(0, BaseY),
            EndPoint = new Point(Largeur, BaseY),
            StrokeThickness = 1,
        };
        ligne.Bind(Shape.StrokeProperty, new DynamicResourceExtension("LineBrush"));
        return ligne;
    }

    /// <summary>line-chart-area (:141) : le d= du path source rejoué tel quel
    /// — les points de la courbe, puis retour à (dernierX,BaseY) puis
    /// (premierX,BaseY), IsClosed=true fermant le tracé sur lui-même (le "Z"
    /// du d= SVG). Fill=SageTintBrush, pas de trait (Stroke jamais posé).</summary>
    private static Path CreerAire(IReadOnlyList<Point> points)
    {
        var segments = new PathSegments();
        foreach (var p in points.Skip(1))
        {
            segments.Add(new LineSegment { Point = p });
        }

        segments.Add(new LineSegment { Point = new Point(points[^1].X, BaseY) });
        segments.Add(new LineSegment { Point = new Point(points[0].X, BaseY) });

        var figure = new PathFigure
        {
            StartPoint = points[0],
            IsClosed = true,
            Segments = segments,
        };

        var chemin = new Path
        {
            Data = new PathGeometry { Figures = new PathFigures { figure } },
        };
        chemin.Bind(Shape.FillProperty, new DynamicResourceExtension("SageTintBrush"));
        return chemin;
    }

    /// <summary>line-chart-line / line-chart-line--secondary (:142/:397) : la
    /// même suite de points, tracée sans remplissage — <paramref
    /// name="cleCouleur"/> sélectionne le pinceau du trait ("Sage600Brush"
    /// pour la série primaire, "InfoBrush" pour la 2e série optionnelle,
    /// Phase F6) : seul point de variation entre les deux classes CSS
    /// partagées, mêmes épaisseur/cap/join.</summary>
    private static Polyline CreerLigne(IReadOnlyList<Point> points, string cleCouleur)
    {
        var ligne = new Polyline
        {
            Points = points.ToList(),
            StrokeThickness = 2,
            StrokeLineCap = PenLineCap.Round,
            StrokeJoin = PenLineJoin.Round,
        };
        ligne.Bind(Shape.StrokeProperty, new DynamicResourceExtension(cleCouleur));
        return ligne;
    }

    /// <summary>line-chart-dot / line-chart-dot--current (:143-146) et leurs
    /// équivalents --secondary (:400-401) : un point creux (rayon 3.5,
    /// Fill=SurfaceBrush, trait <paramref name="cleCouleur"/>) par point, SAUF
    /// le dernier — plus gros (rayon 4.5) et plein (Fill=<paramref
    /// name="cleCouleur"/>, pas de trait). Même paramètre de couleur que
    /// <see cref="CreerLigne"/> (Sage600Brush pour la série primaire,
    /// InfoBrush pour la 2e série optionnelle, Phase F6).</summary>
    private static Ellipse CreerPoint(Point p, bool estCourant, string cleCouleur)
    {
        var rayon = estCourant ? 4.5 : 3.5;
        var point = new Ellipse
        {
            Width = rayon * 2,
            Height = rayon * 2,
        };
        Canvas.SetLeft(point, p.X - rayon);
        Canvas.SetTop(point, p.Y - rayon);

        if (estCourant)
        {
            point.Bind(Shape.FillProperty, new DynamicResourceExtension(cleCouleur));
        }
        else
        {
            point.Bind(Shape.FillProperty, new DynamicResourceExtension("SurfaceBrush"));
            point.Bind(Shape.StrokeProperty, new DynamicResourceExtension(cleCouleur));
            point.StrokeThickness = 2;
        }

        return point;
    }
}
