using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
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
    internal const double Millimetre = 96 / 25.4;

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

    /// <summary>Le trait de contrôle de 5 cm (§233) dans la marge du bas, sous la colonne de gauche, entre les traits de coupe : mesuré à la
    /// règle, il dit si la feuille est sortie à 100 %.</summary>
    public static TraitDeCoupe TraitDeControle { get; } = new(
        Gauche + LargeurCarte / 2 - 25 * Millimetre, Haut + Rangees * HauteurCarte + 5.5 * Millimetre,
        Gauche + LargeurCarte / 2 + 25 * Millimetre, Haut + Rangees * HauteurCarte + 5.5 * Millimetre);

    /// <summary>La légende « 5 cm », au-dessus du trait de contrôle.</summary>
    public static Rect ZoneLegendeControle { get; } = new(
        TraitDeControle.X1, Haut + Rangees * HauteurCarte + 0.8 * Millimetre, 50 * Millimetre, 3.4 * Millimetre);

    /// <summary>La marge du haut, à 2 mm des traits de coupe (§233) : à gauche l'école, la classe et le numéro de la feuille ; à droite la
    /// consigne d'impression.</summary>
    public static Rect ZoneEnTete { get; } = new(Gauche + 2 * Millimetre, Haut - 7 * Millimetre, LargeurCarte - 4 * Millimetre, 6 * Millimetre);

    public static Rect ZoneConsigne { get; } = new(
        Gauche + LargeurCarte + 2 * Millimetre, Haut - 7 * Millimetre, LargeurCarte - 4 * Millimetre, 6 * Millimetre);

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

/// <summary>Une feuille de la planche : jusqu'à dix cartes (<see cref="DocumentCarteScolaireView"/>, le dessin du lot 2), les traits de coupe et, dans
/// les marges (§233), l'école, la classe et le numéro de la feuille, la consigne « Taille réelle » et le trait de contrôle de 5 cm.</summary>
public sealed class PlancheCartesView : UserControl
{
    public const string Consigne = "Imprimez en « Taille réelle » (100 %) : le trait du bas mesure 5 cm.";

    /// <summary>Corps des textes de marge : 6,5 pt.</summary>
    private const double CorpsMarge = 6.5 * 96 / 72;

    /// <param name="enTete">« COMPLEXE SCOLAIRE LA RÉUSSITE », raccourci par « … » s'il ne tient pas.</param>
    /// <param name="numeroFeuille">« · 4e B · feuille 1 sur 3 », jamais raccourci : la classe et le numéro servent à trier les feuilles.</param>
    public PlancheCartesView(IReadOnlyList<DocumentCarteScolaire> cartes, string enTete, string numeroFeuille)
    {
        Width = GeometriePlanche.LargeurPage;
        Height = GeometriePlanche.HauteurPage;
        UseLayoutRounding = false;
        Background = Brushes.White;
        this.Bind(FontFamilyProperty, new DynamicResourceExtension("FontUi"));

        var feuille = new Canvas { Width = Width, Height = Height };
        for (var i = 0; i < cartes.Count && i < GeometriePlanche.Positions.Count; i++)
        {
            var carte = new DocumentCarteScolaireView { DataContext = cartes[i] };
            Canvas.SetLeft(carte, GeometriePlanche.Positions[i].X);
            Canvas.SetTop(carte, GeometriePlanche.Positions[i].Y);
            feuille.Children.Add(carte);
        }

        foreach (var trait in GeometriePlanche.TraitsDeCoupe) feuille.Children.Add(Trait(trait, 0.5));

        // Grille posée à gauche : le nom de l'école cède la place à la classe et au numéro de la feuille quand la ligne ne tient pas.
        var ligne = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), HorizontalAlignment = HorizontalAlignment.Left };
        ligne.Children.Add(Texte(enTete, TextAlignment.Left, TextTrimming.CharacterEllipsis));
        var numero = Texte(numeroFeuille, TextAlignment.Left, TextTrimming.None);
        Grid.SetColumn(numero, 1);
        ligne.Children.Add(numero);
        Placer(feuille, ligne, GeometriePlanche.ZoneEnTete);
        var consigne = Texte(Consigne, TextAlignment.Right, TextTrimming.None);
        consigne.TextWrapping = TextWrapping.Wrap;
        Placer(feuille, consigne, GeometriePlanche.ZoneConsigne);

        var controle = GeometriePlanche.TraitDeControle;
        const double demiTaquet = 1.2 * GeometriePlanche.Millimetre;
        feuille.Children.Add(Trait(controle, 0.75));
        feuille.Children.Add(Trait(new TraitDeCoupe(controle.X1, controle.Y1 - demiTaquet, controle.X1, controle.Y1 + demiTaquet), 0.75));
        feuille.Children.Add(Trait(new TraitDeCoupe(controle.X2, controle.Y2 - demiTaquet, controle.X2, controle.Y2 + demiTaquet), 0.75));
        Placer(feuille, Texte("5 cm", TextAlignment.Center, TextTrimming.None), GeometriePlanche.ZoneLegendeControle);

        Content = feuille;
    }

    private static Line Trait(TraitDeCoupe trait, double epaisseur) => new()
    {
        StartPoint = new Point(trait.X1, trait.Y1),
        EndPoint = new Point(trait.X2, trait.Y2),
        Stroke = Brushes.Black,
        StrokeThickness = epaisseur,
    };

    private static TextBlock Texte(string texte, TextAlignment alignement, TextTrimming coupe) => new()
    {
        Text = texte,
        FontSize = CorpsMarge,
        Foreground = Brushes.Black,
        TextAlignment = alignement,
        TextTrimming = coupe,
        VerticalAlignment = VerticalAlignment.Center,
    };

    /// <summary>Pose <paramref name="contenu"/> dans un cadre de la taille exacte de <paramref name="zone"/>, centré en hauteur.</summary>
    private static void Placer(Canvas feuille, Control contenu, Rect zone)
    {
        var cadre = new Border { Width = zone.Width, Height = zone.Height, Child = contenu };
        Canvas.SetLeft(cadre, zone.X);
        Canvas.SetTop(cadre, zone.Y);
        feuille.Children.Add(cadre);
    }
}
