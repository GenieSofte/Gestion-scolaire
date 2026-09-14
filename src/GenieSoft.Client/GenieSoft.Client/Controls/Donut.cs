using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace GenieSoft.Client.Controls;

/// <summary>Un segment du donut, tel que le connaît l'appelant : sa part du
/// cercle (0-100) et sa couleur. Dessiné dans l'ORDRE de la collection, le
/// premier commençant en haut (voir <see cref="Donut"/>).</summary>
/// <param name="Pourcentage">Part du cercle, en pourcentage (0-100). La somme
/// des segments n'est pas validée ici — comme le SVG source
/// (stroke-dasharray/dashoffset bruts), un total &lt; 100 laisse un blanc sur
/// la piste de fond, un total &gt; 100 fait chevaucher le dernier segment sur
/// le premier ; à l'appelant de fournir des pourcentages cohérents.</param>
/// <param name="Couleur">Pinceau du trait de ce segment.</param>
public sealed record SegmentDonut(double Pourcentage, IBrush Couleur);

/// <summary>Projection interne d'un <see cref="SegmentDonut"/> pour
/// l'affichage : angles de départ/arrivée déjà cumulés contre les segments
/// précédents (StartAngle = -90 + somme_precedente×3.6, SweepAngle =
/// Pourcentage×3.6). Même raison d'être que NavElementAffiche/NavGroupeAffiche
/// dans AppShell.cs : le calcul dépend de tout le reste de la collection, pas
/// juste de l'élément courant, donc ne peut pas se faire par un binding
/// simple dans le gabarit — voir <see cref="Donut.OnPropertyChanged"/>.</summary>
public sealed record SegmentDonutAffiche(double StartAngle, double SweepAngle, IBrush Couleur);

/// <summary>
/// Anneau de répartition à segments multiples (design-system.css:407-415,
/// tableau-de-bord.html:155-165). Verrou technique résolu par précédent :
/// comme <see cref="Spinner"/> (un anneau à UN segment ouvert), ce contrôle
/// utilise <see cref="Avalonia.Controls.Shapes.Arc"/> avec StartAngle/
/// SweepAngle plutôt qu'une Ellipse à StrokeDashArray — cette dernière produit
/// un pointillé et non un arc continu dès que la valeur absolue du tiret ne
/// correspond plus exactement à la circonférence réelle (voir Spinner.cs et
/// sa justification détaillée). Ici, plusieurs Arc (un par segment) plutôt
/// qu'un seul, chacun démarrant exactement là où le précédent s'arrête.
///
/// -90° de décalage initial (voir <see cref="SegmentDonutAffiche"/>) reproduit
/// transform="rotate(-90 60 60)" du SVG source : le premier segment démarre
/// en haut du cercle, pas à droite (l'angle 0 par défaut d'Arc).
///
/// La légende (chart-legend, tableau-de-bord.html:166-170) n'est PAS un
/// sous-élément de ce contrôle — elle vit hors de .donut-wrap dans le HTML
/// source, donc hors de Donut ici aussi : c'est à l'écran appelant de la
/// construire à côté (voir Views/PrimitivesGraphiquesDemoView.axaml).
/// </summary>
public class Donut : TemplatedControl
{
    public static readonly StyledProperty<IEnumerable<SegmentDonut>?> SegmentsProperty =
        AvaloniaProperty.Register<Donut, IEnumerable<SegmentDonut>?>(nameof(Segments));

    public static readonly StyledProperty<string?> TexteCentreProperty =
        AvaloniaProperty.Register<Donut, string?>(nameof(TexteCentre));

    public static readonly StyledProperty<string?> LibelleCentreProperty =
        AvaloniaProperty.Register<Donut, string?>(nameof(LibelleCentre));

    public static readonly DirectProperty<Donut, IReadOnlyList<SegmentDonutAffiche>> SegmentsAffichesProperty =
        AvaloniaProperty.RegisterDirect<Donut, IReadOnlyList<SegmentDonutAffiche>>(
            nameof(SegmentsAffiches), o => o.SegmentsAffiches);

    private IReadOnlyList<SegmentDonutAffiche> _segmentsAffiches = [];

    public IEnumerable<SegmentDonut>? Segments
    {
        get => GetValue(SegmentsProperty);
        set => SetValue(SegmentsProperty, value);
    }

    /// <summary>Le gros pourcentage central (ex. "89 %"), classe "stat".</summary>
    public string? TexteCentre
    {
        get => GetValue(TexteCentreProperty);
        set => SetValue(TexteCentreProperty, value);
    }

    /// <summary>Le petit texte sous TexteCentre (ex. "à jour"), classe "xs".</summary>
    public string? LibelleCentre
    {
        get => GetValue(LibelleCentreProperty);
        set => SetValue(LibelleCentreProperty, value);
    }

    /// <summary>Projection affichable de <see cref="Segments"/>, angles déjà
    /// cumulés — c'est elle que le gabarit lie (ItemsSource), jamais Segments
    /// directement. Recalculée par <see cref="OnPropertyChanged"/> à chaque
    /// changement de Segments.</summary>
    public IReadOnlyList<SegmentDonutAffiche> SegmentsAffiches
    {
        get => _segmentsAffiches;
        private set => SetAndRaise(SegmentsAffichesProperty, ref _segmentsAffiches, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SegmentsProperty)
        {
            SegmentsAffiches = Projeter(Segments);
        }
    }

    private static IReadOnlyList<SegmentDonutAffiche> Projeter(IEnumerable<SegmentDonut>? segments)
    {
        var affiches = new List<SegmentDonutAffiche>();
        var cumulPourcentage = 0d;
        foreach (var segment in segments ?? Enumerable.Empty<SegmentDonut>())
        {
            var depart = -90d + cumulPourcentage * 3.6d;
            var balayage = segment.Pourcentage * 3.6d;
            affiches.Add(new SegmentDonutAffiche(depart, balayage, segment.Couleur));
            cumulPourcentage += segment.Pourcentage;
        }

        return affiches;
    }
}
