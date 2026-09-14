using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using GenieSoft.Client.Controls;

namespace GenieSoft.Client.ViewModels;

/// <summary>
/// Alimente PrimitivesGraphiquesDemoView (tâche E1, vérification visuelle des
/// 3 primitives de graphique du futur tableau de bord). Segments/Points sont
/// posés ici plutôt qu'en XAML : Donut.Segments (IEnumerable&lt;SegmentDonut&gt;)
/// et MiniCourbe.Points (IEnumerable&lt;Point&gt;) n'ont pas de TypeConverter
/// XAML permettant de les écrire en attribut, et un x:Array de records à
/// constructeur positionnel dont un champ est un pinceau de ressource
/// (SegmentDonut.Couleur) n'est de toute façon pas exprimable proprement en
/// XAML pur (DynamicResource n'a pas de sens dans un x:Arguments). Même
/// raisonnement que GalerieTokensViewModel pour ses propres listes figées.
/// </summary>
public sealed class PrimitivesGraphiquesDemoViewModel
{
    public PrimitivesGraphiquesDemoViewModel()
    {
        Segments = ConstruireSegments();
        Points = ConstruirePoints();
    }

    /// <summary>Les 3 segments exacts de tableau-de-bord.html:161-163 :
    /// 89 % à jour, 4 % en retard, 7 % impayé.</summary>
    public IReadOnlyList<SegmentDonut> Segments { get; }

    /// <summary>Les 6 points exacts de tableau-de-bord.html:139 (d= du path
    /// et points de la polyline), coordonnées du viewBox 520×170.</summary>
    public IReadOnlyList<Point> Points { get; }

    private static IReadOnlyList<SegmentDonut> ConstruireSegments() =>
    [
        new(89, Pinceau("SuccessBrush")),
        new(4, Pinceau("WarnBrush")),
        new(7, Pinceau("DangerBrush")),
    ];

    private static IReadOnlyList<Point> ConstruirePoints() =>
    [
        new(0, 130),
        new(104, 112.4),
        new(208, 91.3),
        new(312, 68.2),
        new(416, 32.2),
        new(520, 20),
    ];

    /// <summary>Même mécanisme de résolution que le converter RessourceEnPinceau
    /// (Converters/RessourceConverters.cs), utilisé ici directement plutôt que
    /// via un binding+converter : SegmentDonut.Couleur veut un IBrush déjà
    /// résolu, pas une clé de ressource à résoudre plus tard dans le
    /// gabarit.</summary>
    private static IBrush Pinceau(string cle)
        => Application.Current!.TryGetResource(cle, Application.Current.ActualThemeVariant, out var v) && v is IBrush pinceau
            ? pinceau
            : Brushes.Transparent;
}
