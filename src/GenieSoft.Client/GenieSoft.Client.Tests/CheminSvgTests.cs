using System.Globalization;
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using GenieSoft.IconGen;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// SVG 1.1 §8.3.6 et la mini-syntaxe de chemin d'Avalonia ne lisent pas de la
/// même façon les commandes lissées S/s et T/t.
///
/// SVG : le premier point de contrôle réfléchit celui de la commande
/// PRÉCÉDENTE, et seulement si celle-ci est de la même famille (C/c/S/s pour S,
/// Q/q/T/t pour T) ; sinon il est confondu avec le point courant.
///
/// Avalonia : un unique point de contrôle mémorisé, alimenté par toutes les
/// commandes courbes (cubiques ET quadratiques), qu'il réfléchit dès qu'il
/// existe, quelle que soit la commande qui précède. Ni une ligne (L/H/V) ni un
/// M de nouveau sous-chemin ne l'effacent ; un Z et un A, eux, l'effacent —
/// mesuré sur Avalonia 12.1.2, voir
/// LaMemoireLisseeDAvaloniaSurvitAUnMMaisPasAUnZNiAUnA ci-dessous.
///
/// Les deux lectures divergent donc quand un S/T suit une commande non courbe
/// alors qu'une courbe a déjà été tracée quelque part avant. Recopier le « d »
/// verbatim porte alors une forme fausse — c'est arrivé à i-bell.
///
/// Le modèle du générateur, lui, n'efface jamais la mémoire, pas même sur un Z
/// ou un A : sur-approximation délibérée, qui ne peut produire qu'une chaîne
/// inutilement explicite, jamais une forme fausse. La démonstration est dans
/// l'en-tête de CheminSvg.
/// </summary>
public class CheminSvgTests
{
    [Fact]
    public void UnSApresUneCommandeNonCourbeDevientUnCExplicite()
    {
        // i-bell, le seul chemin divergent de PLAN/prototype/icons.svg.
        // Le S suit un « h » : SVG confond son premier point de contrôle avec
        // le point courant (4.5,16) ; Avalonia réfléchit (19.5,16) et obtient
        // (−10.5,16), d'où des bornes commençant à X = −1,799.
        Assert.Equal(
            "M6 10.5a6 6 0 0 1 12 0c0 4 1.5 5.5 1.5 5.5h-15C4.5 16 6 14.5 6 10.5z",
            CheminSvg.Normaliser(
                "M6 10.5a6 6 0 0 1 12 0c0 4 1.5 5.5 1.5 5.5h-15S6 14.5 6 10.5z"));
    }

    [Fact]
    public void UnSApresUneCubiqueResteIntact()
    {
        // i-users : le « s » suit un « c ». Les deux dialectes réfléchissent le
        // même point de contrôle — rien à réécrire, la chaîne sort à l'octet près.
        const string d = "M3 20c0-3.3 2.7-6 6-6s6 2.7 6 6";
        Assert.Equal(d, CheminSvg.Normaliser(d));
    }

    [Fact]
    public void UnSSansCourbeAnterieureResteIntact()
    {
        // i-eye : le S suit immédiatement le M, aucune courbe n'a encore été
        // tracée. Avalonia n'a donc rien à réfléchir et prend lui aussi le point
        // courant — voir LesCasLaissesIntactsSeLisentPareilDansLesDeuxDialectes.
        const string d = "M2.5 12S6 5.5 12 5.5 21.5 12 21.5 12 18 18.5 12 18.5 2.5 12 2.5 12z";
        Assert.Equal(d, CheminSvg.Normaliser(d));
    }

    [Fact]
    public void UnTApresUneCommandeNonQuadratiqueDevientUnQExplicite()
    {
        // Aucun T/t dans icons.svg aujourd'hui : cas construit, pour que le
        // générateur ne puisse pas mal porter le jour où il en arrivera un.
        Assert.Equal("M0,0 Q0,5 5,0 L10,0 Q10 0 0,10",
            CheminSvg.Normaliser("M0,0 Q0,5 5,0 L10,0 T0,10"));
    }

    [Fact]
    public void UnTApresUneCubiqueDevientUnQExplicite()
    {
        // Avalonia partage une seule mémoire de point de contrôle entre
        // cubiques et quadratiques : il réfléchirait ici le contrôle du C.
        // SVG ne réfléchit que la quadratique précédente — ici il n'y en a pas.
        Assert.Equal("M0,0 C0,5 5,5 5,0 Q5 0 0,10",
            CheminSvg.Normaliser("M0,0 C0,5 5,5 5,0 T0,10"));
    }

    [Fact]
    public void UnSApresUneQuadratiqueDevientUnCExplicite()
    {
        // Symétrique du précédent : SVG ne réfléchit pas une quadratique dans
        // un S, Avalonia si.
        Assert.Equal("M0,0 Q0,5 5,0 C5 0 10,10 0,10",
            CheminSvg.Normaliser("M0,0 Q0,5 5,0 S10,10 0,10"));
    }

    [Fact]
    public void UnSRelatifDevientUnCRelatif()
    {
        // Un « s » divergent se réécrit en « c », et son premier point de
        // contrôle relatif vaut 0 0 — le point courant lui-même.
        Assert.Equal("M0,0 c0,5 5,5 5,0 l5,0 c0 0 5,10 -5,10",
            CheminSvg.Normaliser("M0,0 c0,5 5,5 5,0 l5,0 s5,10 -5,10"));
    }

    [Fact]
    public void SeulLePremierJeuDUnSMultipleEstReecrit()
    {
        // Les jeux suivants d'un S répété ont bien un S pour prédécesseur : les
        // deux dialectes s'accordent dessus, ils doivent rester des S.
        Assert.Equal("M0,0 C0,5 5,5 5,0 L10,0 C10 0 10,10 0,10 S-10,20 0,20",
            CheminSvg.Normaliser("M0,0 C0,5 5,5 5,0 L10,0 S10,10 0,10 -10,20 0,20"));
    }

    [Fact]
    public void UneCommandeInconnueEstRefusee()
    {
        // Le générateur préfère s'arrêter que porter en silence une syntaxe
        // qu'il ne sait pas lire.
        Assert.Throws<NotSupportedException>(() => CheminSvg.Normaliser("M0,0 X5,5"));
    }

    [AvaloniaFact]
    public void LesCasLaissesIntactsSeLisentPareilDansLesDeuxDialectes()
    {
        // Justifie de ne PAS réécrire les S/T non divergents : les segments que
        // construit Avalonia à partir de la forme lissée doivent être
        // identiques, point de contrôle par point de contrôle, à ceux de
        // l'équivalent SVG explicite — pas seulement leurs Bounds, qui peuvent
        // coïncider pour deux courbes différentes. C'est arrivé au cas i-users
        // ci-dessous : « c0 0 … » et « c3.3 0 … » ont la même boîte englobante
        // (9,14)-(15,20) mais ne sont pas la même courbe (Point1 = (9,14) contre
        // (12.3,14)) ; seule la comparaison de segments distingue les deux.
        (string Lisse, string Explicite)[] cas =
        [
            // i-eye
            ("M2.5 12S6 5.5 12 5.5 21.5 12 21.5 12 18 18.5 12 18.5 2.5 12 2.5 12z",
             "M2.5 12C2.5 12 6 5.5 12 5.5S21.5 12 21.5 12 18 18.5 12 18.5 2.5 12 2.5 12z"),
            // Forme construite (pas celle d'icons.svg) : un S précédé d'un A,
            // pour sonder la même structure que i-map-pin sans reproduire son
            // « d » exact.
            ("M12 21S4.5 14 4.5 9.5a7.5 7.5 0 0 1 15 0C19.5 14 12 21 12 21z",
             "M12 21C12 21 4.5 14 4.5 9.5a7.5 7.5 0 0 1 15 0C19.5 14 12 21 12 21z"),
            // i-users : « s » suit un « c ». SVG réfléchit son point de contrôle
            // (5.7,14) autour du point courant (9,14) et obtient (12.3,14) —
            // l'équivalent explicite est donc « c3.3 0 … », pas « c0 0 … ».
            ("M3 20c0-3.3 2.7-6 6-6s6 2.7 6 6",
             "M3 20c0-3.3 2.7-6 6-6c3.3 0 6 2.7 6 6"),
        ];

        foreach (var (lisse, explicite) in cas)
        {
            Assert.Equal(DecrireSegments(explicite), DecrireSegments(lisse));
        }
    }

    [AvaloniaFact]
    public void LaMemoireLisseeDAvaloniaSurvitAUnMMaisPasAUnZNiAUnA()
    {
        // Sonde les quatre affirmations que porte la description du dialecte
        // (en-tête de CheminSvg et de cette classe), sur les points de contrôle
        // réels qu'expose PathGeometry.Parse — pas sur des Bounds, que deux
        // courbes différentes peuvent partager. C'est la seule preuve in-repo
        // de ce que fait vraiment Avalonia 12.1.2 : si une version future
        // changeait d'avis sur le Z, sur l'arc ou sur le partage de la mémoire,
        // ce test le dirait, en nommant le cas.
        //
        // Le modèle du générateur reste, lui, plus large que ces mesures (il
        // n'efface jamais la mémoire) ; il n'a donc pas à suivre ce test.
        (string Cas, string D, string Attendu)[] mesures =
        [
            ("un M de nouveau sous-chemin n'efface PAS la mémoire",
             "M0 0 C0 5 5 5 10 0 M20 0 L30 0 S40 10 50 0",
             "M0,0 C0,5 5,5 10,0 M20,0 L30,0 C55,-5 40,10 50,0"),

            ("un Z efface la mémoire : le S y résout sur le point courant",
             "M0 0 C0 5 5 5 10 0 Z M20 0 L30 0 S40 10 50 0",
             "M0,0 C0,5 5,5 10,0 M20,0 L30,0 C30,0 40,10 50,0"),

            ("un A efface la mémoire : le S y résout sur le point courant",
             "M0 0 C0 5 5 5 10 0 A5 5 0 0 1 20 0 L30 0 S40 10 50 0",
             "M0,0 C0,5 5,5 10,0 A20,0 L30,0 C30,0 40,10 50,0"),

            ("mémoire unique, partagée : un T réfléchit le contrôle d'un C",
             "M0 0 C0 5 5 5 10 0 T20 10",
             "M0,0 C0,5 5,5 10,0 Q15,-5 20,10"),

            ("mémoire unique, partagée : un S réfléchit le contrôle d'un Q",
             "M0 0 Q0 5 10 0 S20 10 30 0",
             "M0,0 Q0,5 10,0 C20,-5 20,10 30,0"),
        ];

        foreach (var (cas, d, attendu) in mesures)
        {
            Assert.Equal($"{cas} : {attendu}", $"{cas} : {DecrireSegments(d)}");
        }
    }

    /// <summary>Décrit une géométrie par la suite de ses points de contrôle et
    /// d'arrivée — le point de départ, puis un jeton par segment (C, Q, L, A) —
    /// pour comparer deux chemins sur leur forme réelle plutôt que sur leur
    /// boîte englobante, que deux courbes différentes peuvent partager.</summary>
    private static string DecrireSegments(string d)
    {
        var geometrie = PathGeometry.Parse(d);
        var figures = geometrie.Figures!;
        var jetons = new List<string>();
        foreach (var figure in figures)
        {
            jetons.Add($"M{Arrondi(figure.StartPoint)}");
            foreach (var segment in figure.Segments!)
            {
                jetons.Add(segment switch
                {
                    BezierSegment b => $"C{Arrondi(b.Point1)} {Arrondi(b.Point2)} {Arrondi(b.Point3)}",
                    QuadraticBezierSegment q => $"Q{Arrondi(q.Point1)} {Arrondi(q.Point2)}",
                    LineSegment l => $"L{Arrondi(l.Point)}",
                    ArcSegment a => $"A{Arrondi(a.Point)}",
                    _ => segment.GetType().Name,
                });
            }
        }
        return string.Join(' ', jetons);
    }

    private static string Arrondi(Point p) =>
        $"{p.X.ToString("0.####", CultureInfo.InvariantCulture)},{p.Y.ToString("0.####", CultureInfo.InvariantCulture)}";
}
