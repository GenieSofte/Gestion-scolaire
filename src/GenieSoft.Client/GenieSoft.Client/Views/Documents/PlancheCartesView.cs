using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using GenieSoft.Client.ViewModels.Documents;

namespace GenieSoft.Client.Views.Documents;

/// <summary>Un trait de coupe de la planche, en pixels de la page (96 ppp).</summary>
public sealed record TraitDeCoupe(double X1, double Y1, double X2, double Y2);

/// <summary>
/// La feuille A4 des cartes (RAPPORT.md §127.6-C, lot 3) : 2 colonnes de 5 cartes CR80 jointives, centrées, avec des traits de coupe dans les marges
/// (5 mm de long, à 1 mm des cartes), pour découper au massicot sur chaque ligne. La page mesure exactement la feuille du PDF (595 × 842 pt à 96 ppp) :
/// rejouée à l'échelle 0,75, chaque carte garde 85,6 × 54 mm.
/// </summary>
public static class GeometriePlanche
{
    private const double Millimetre = 96 / 25.4;

    public static readonly double LargeurPage = FormatPagePdf.A4.Largeur * 4 / 3;
    public static readonly double HauteurPage = FormatPagePdf.A4.Hauteur * 4 / 3;
    public const double LargeurCarte = 323.53;
    public const double HauteurCarte = 204.09;
    public const int Colonnes = 2;
    public const int Rangees = 5;

    public static readonly double Gauche = (LargeurPage - Colonnes * LargeurCarte) / 2;
    public static readonly double Haut = (HauteurPage - Rangees * HauteurCarte) / 2;

    private static readonly double LongueurTrait = 5 * Millimetre;
    private static readonly double EcartTrait = 1 * Millimetre;

    /// <summary>Le coin haut gauche de chaque carte, ligne par ligne : la première carte en haut à gauche, la deuxième à sa droite.</summary>
    public static IReadOnlyList<Point> Positions { get; } =
    [
        .. Enumerable.Range(0, Colonnes * Rangees).Select(i => new Point(Gauche + i % Colonnes * LargeurCarte, Haut + i / Colonnes * HauteurCarte)),
    ];

    /// <summary>Chaque ligne de coupe marquée à ses deux bouts, hors des cartes : 3 verticales et 6 horizontales.</summary>
    public static IReadOnlyList<TraitDeCoupe> TraitsDeCoupe { get; } = CalculerTraits();

    private static List<TraitDeCoupe> CalculerTraits()
    {
        var traits = new List<TraitDeCoupe>();
        var bas = Haut + Rangees * HauteurCarte;
        var droite = Gauche + Colonnes * LargeurCarte;
        for (var c = 0; c <= Colonnes; c++)
        {
            var x = Gauche + c * LargeurCarte;
            traits.Add(new TraitDeCoupe(x, Haut - EcartTrait - LongueurTrait, x, Haut - EcartTrait));
            traits.Add(new TraitDeCoupe(x, bas + EcartTrait, x, bas + EcartTrait + LongueurTrait));
        }

        for (var r = 0; r <= Rangees; r++)
        {
            var y = Haut + r * HauteurCarte;
            traits.Add(new TraitDeCoupe(Gauche - EcartTrait - LongueurTrait, y, Gauche - EcartTrait, y));
            traits.Add(new TraitDeCoupe(droite + EcartTrait, y, droite + EcartTrait + LongueurTrait, y));
        }

        return traits;
    }
}

/// <summary>Une feuille de la planche : jusqu'à dix cartes (<see cref="DocumentCarteScolaireView"/>, le dessin du lot 2) et les traits de coupe.</summary>
public sealed class PlancheCartesView : UserControl
{
    public PlancheCartesView(IReadOnlyList<DocumentCarteScolaire> cartes)
    {
        Width = GeometriePlanche.LargeurPage;
        Height = GeometriePlanche.HauteurPage;
        UseLayoutRounding = false;
        Background = Brushes.White;

        var feuille = new Canvas { Width = Width, Height = Height };
        for (var i = 0; i < cartes.Count && i < GeometriePlanche.Positions.Count; i++)
        {
            var carte = new DocumentCarteScolaireView { DataContext = cartes[i] };
            Canvas.SetLeft(carte, GeometriePlanche.Positions[i].X);
            Canvas.SetTop(carte, GeometriePlanche.Positions[i].Y);
            feuille.Children.Add(carte);
        }

        foreach (var trait in GeometriePlanche.TraitsDeCoupe)
        {
            feuille.Children.Add(new Line
            {
                StartPoint = new Point(trait.X1, trait.Y1),
                EndPoint = new Point(trait.X2, trait.Y2),
                Stroke = Brushes.Black,
                StrokeThickness = 0.5,
            });
        }

        Content = feuille;
    }
}
