using System.Globalization;

namespace GenieSoft.IconGen;

/// <summary>
/// Rend explicites les commandes lissées (S/s, T/t) d'un attribut « d » SVG que
/// la mini-syntaxe de chemin d'Avalonia ne lirait pas comme SVG 1.1.
///
/// Le générateur recopiait l'attribut « d » verbatim, ce qui est correct tant
/// que les deux langages lisent la même chaîne de la même façon. Ce n'est pas
/// toujours le cas :
///
/// SVG 1.1 §8.3.6 — le premier point de contrôle d'un S (resp. T) est le reflet
/// du dernier point de contrôle de la commande PRÉCÉDENTE, et seulement si
/// celle-ci est un C/c/S/s (resp. un Q/q/T/t) ; sinon il est confondu avec le
/// point courant.
///
/// Avalonia — un unique point de contrôle mémorisé, alimenté indifféremment par
/// les cubiques ET les quadratiques, réfléchi dès qu'il existe quelle que soit
/// la commande qui précède. Mesuré, pas supposé, sur Avalonia 12.1.2 : la sonde
/// lit les points de contrôle que PathGeometry.Parse construit réellement (voir
/// LaMemoireLisseeDAvaloniaSurvitAUnMMaisPasAUnZNiAUnA dans CheminSvgTests) :
///   - une ligne (L/H/V) et un M de nouveau sous-chemin ne l'effacent PAS ;
///   - un Z/z l'efface, et un A/a aussi — le S/T qui suit résout alors sur le
///     point courant, c'est-à-dire comme SVG ;
///   - la mémoire est bien UNIQUE : un T après un C réfléchit le second point
///     de contrôle du C, un S après un Q réfléchit le point de contrôle du Q.
///
/// Les deux lectures divergent donc dès qu'un S/T suit une commande non courbe
/// alors qu'une courbe a déjà été tracée plus haut dans le chemin. C'est le cas
/// de i-bell (« …h-15S6 14.5 6 10.5z »), dont la forme livrée débordait de
/// 6,3 unités hors de la zone de dessin 24×24.
///
/// SUR-APPROXIMATION DÉLIBÉRÉE. Le modèle codé dans Parcourir n'efface jamais
/// cette mémoire — pas même sur un Z ou un A. Sa mémoire est donc un sur-ensemble
/// strict de la vraie, et l'ensemble des divergences qu'il voit contient celui
/// des divergences réelles. Ce n'est pas un oubli, c'est le sens sûr :
///   - Faux négatif impossible : quand le modèle conclut à l'accord, les deux
///     dialectes s'accordent vraiment. Ou bien SVG réfléchit, et la commande
///     immédiatement précédente est alors une courbe qui vient d'écrire la
///     mémoire — aucun Z ni A n'a pu s'intercaler entre elle et le S/T ; ou bien
///     les deux valent le point courant, et un Avalonia qui aurait oublié sa
///     mémoire vaut lui aussi le point courant.
///   - Faux positif possible, et inoffensif : sur un S/T séparé de sa dernière
///     courbe par un Z ou un A, le générateur écrit un C/Q explicite alors
///     qu'Avalonia lisait déjà juste. Le point de contrôle inséré est celui de
///     SVG, donc la forme reste exactement celle de SVG — seule la chaîne est
///     plus longue. Aucun chemin d'icons.svg n'est dans ce cas aujourd'hui.
/// Une forme fausse est donc impossible ; seule une normalisation superflue
/// l'est. Élargir le modèle à la vraie mémoire ne corrigerait rien, cela ne
/// raccourcirait que des chaînes.
///
/// La réécriture est chirurgicale : seul le jeu de coordonnées réellement
/// divergent devient un C/c (resp. Q/q) explicite, en insérant le point de
/// contrôle voulu par SVG. Tout le reste de la chaîne — séparateurs, notation
/// des nombres, commandes lissées sur lesquelles les deux dialectes
/// s'accordent — ressort à l'octet près.
/// </summary>
public static class CheminSvg
{
    private readonly record struct Point(double X, double Y);

    /// <param name="Lettre">Commande effective : celle écrite, ou celle héritée
    /// pour un jeu de coordonnées implicite (un M suivi de plusieurs jeux
    /// enchaîne des L, conformément à SVG 1.1).</param>
    /// <param name="Explicite">Faux quand le jeu ne portait pas sa lettre.</param>
    /// <param name="Debut">Début du texte brut de ce jeu dans la chaîne source,
    /// séparateurs qui le précèdent compris : la concaténation des textes bruts
    /// de tous les jeux redonne la chaîne d'origine.</param>
    private sealed record Jeu(char Lettre, bool Explicite, double[] Args, int Debut, int Fin, int DebutArgs);

    public static string Normaliser(string d)
    {
        var jeux = Decouper(d);
        if (jeux.Count == 0) return d;

        var textes = new List<string>(jeux.Count);
        foreach (var jeu in jeux) textes.Add(d[jeu.Debut..jeu.Fin]);

        Parcourir(jeux, (indice, jeu, courant, controleSvg, controleAvalonia) =>
        {
            if (Confondus(controleSvg, controleAvalonia)) return;

            var cubique = jeu.Lettre is 'S' or 's';
            var relatif = char.IsLower(jeu.Lettre);
            var lettre = cubique ? (relatif ? 'c' : 'C') : (relatif ? 'q' : 'Q');

            // Un jeu relatif exprime son point de contrôle par rapport au point
            // courant ; SVG le veut confondu avec lui, d'où « 0 0 ».
            var insere = relatif
                ? $"{Nombre(controleSvg.X - courant.X)} {Nombre(controleSvg.Y - courant.Y)}"
                : $"{Nombre(controleSvg.X)} {Nombre(controleSvg.Y)}";

            // Les séparateurs qui précèdent le jeu sont conservés tels quels ;
            // seule la lettre est remplacée et le point de contrôle inséré.
            var avant = jeu.Explicite ? d[jeu.Debut..(jeu.DebutArgs - 1)] : d[jeu.Debut..jeu.DebutArgs];
            var args = d[jeu.DebutArgs..jeu.Fin];
            textes[indice] = avant + lettre + insere + (EstSeparateur(args[0]) ? args : " " + args);

            // Le jeu suivant, s'il héritait de cette lettre lissée, doit
            // désormais la porter : la lettre écrite ici n'est plus la sienne.
            if (indice + 1 < jeux.Count
                && !jeux[indice + 1].Explicite
                && jeux[indice + 1].Lettre == jeu.Lettre)
            {
                var suivant = jeux[indice + 1];
                textes[indice + 1] =
                    d[suivant.Debut..suivant.DebutArgs] + jeu.Lettre + d[suivant.DebutArgs..suivant.Fin];
            }
        });

        var resultat = d[..jeux[0].Debut] + string.Concat(textes);

        // Garde-fou : le générateur ne doit jamais pouvoir livrer un chemin dont
        // les deux dialectes ne donnent pas la même forme.
        var restantes = 0;
        Parcourir(Decouper(resultat), (_, _, _, svg, avalonia) =>
        {
            if (!Confondus(svg, avalonia)) restantes++;
        });
        if (restantes > 0)
        {
            throw new NotSupportedException(
                $"Normalisation incomplète : {restantes} commande(s) lissée(s) restent " +
                $"ambiguës entre SVG et Avalonia dans « {resultat} ».");
        }

        return resultat;
    }

    private static string Nombre(double valeur) =>
        valeur.ToString("0.####", CultureInfo.InvariantCulture);

    private static bool Confondus(Point a, Point b) =>
        Math.Abs(a.X - b.X) < 1e-9 && Math.Abs(a.Y - b.Y) < 1e-9;

    private static Point Reflet(Point controle, Point courant) =>
        new((2 * courant.X) - controle.X, (2 * courant.Y) - controle.Y);

    /// <summary>
    /// Rejoue le chemin et signale chaque S/s/T/t en donnant, côte à côte, le
    /// point de contrôle qu'y verrait SVG et celui qu'y verrait Avalonia.
    /// </summary>
    private static void Parcourir(
        List<Jeu> jeux,
        Action<int, Jeu, Point, Point, Point> surCommandeLissee)
    {
        var courant = new Point(0, 0);
        var debutSousChemin = new Point(0, 0);
        var lettrePrecedente = '\0';

        // Mémoire d'Avalonia : une seule, partagée par toutes les courbes, et
        // jamais effacée ici — le vrai Avalonia l'oublie après un Z ou un A,
        // cette mémoire-ci est volontairement un sur-ensemble de la sienne
        // (démonstration dans l'en-tête de la classe : elle ne peut produire
        // qu'une normalisation superflue, jamais une forme fausse).
        Point? controleAvalonia = null;
        // Mémoires de SVG : une par famille, et seule la commande immédiatement
        // précédente peut être réfléchie.
        Point? controleCubiqueSvg = null;
        Point? controleQuadratiqueSvg = null;

        for (var i = 0; i < jeux.Count; i++)
        {
            var jeu = jeux[i];
            var a = jeu.Args;
            var relatif = char.IsLower(jeu.Lettre);
            var origine = relatif ? courant : new Point(0, 0);
            Point Abs(int k) => new(origine.X + a[k], origine.Y + a[k + 1]);

            switch (char.ToUpperInvariant(jeu.Lettre))
            {
                case 'M':
                    courant = Abs(0);
                    debutSousChemin = courant;
                    break;

                case 'L':
                    courant = Abs(0);
                    break;

                case 'H':
                    courant = new Point(origine.X + a[0], courant.Y);
                    break;

                case 'V':
                    courant = new Point(courant.X, origine.Y + a[0]);
                    break;

                case 'C':
                {
                    var controle2 = Abs(2);
                    courant = Abs(4);
                    controleAvalonia = controle2;
                    controleCubiqueSvg = controle2;
                    break;
                }

                case 'Q':
                {
                    var controle = Abs(0);
                    courant = Abs(2);
                    controleAvalonia = controle;
                    controleQuadratiqueSvg = controle;
                    break;
                }

                case 'S':
                {
                    var svg = lettrePrecedente is 'C' or 'c' or 'S' or 's' && controleCubiqueSvg is { } cs
                        ? Reflet(cs, courant)
                        : courant;
                    var avalonia = controleAvalonia is { } ca ? Reflet(ca, courant) : courant;
                    surCommandeLissee(i, jeu, courant, svg, avalonia);

                    var controle2 = Abs(0);
                    courant = Abs(2);
                    controleAvalonia = controle2;
                    controleCubiqueSvg = controle2;
                    break;
                }

                case 'T':
                {
                    var svg = lettrePrecedente is 'Q' or 'q' or 'T' or 't' && controleQuadratiqueSvg is { } qs
                        ? Reflet(qs, courant)
                        : courant;
                    var avalonia = controleAvalonia is { } ca ? Reflet(ca, courant) : courant;
                    surCommandeLissee(i, jeu, courant, svg, avalonia);

                    courant = Abs(0);
                    controleAvalonia = svg;
                    controleQuadratiqueSvg = svg;
                    break;
                }

                case 'A':
                    courant = new Point(origine.X + a[5], origine.Y + a[6]);
                    break;

                case 'Z':
                    courant = debutSousChemin;
                    break;
            }

            lettrePrecedente = jeu.Lettre;
        }
    }

    private static int NombreDArguments(char lettre) => char.ToUpperInvariant(lettre) switch
    {
        'M' or 'L' or 'T' => 2,
        'H' or 'V' => 1,
        'C' => 6,
        'S' or 'Q' => 4,
        'A' => 7,
        'Z' => 0,
        _ => throw new NotSupportedException($"Commande de chemin SVG non gérée : « {lettre} »."),
    };

    /// <summary>SVG 1.1 : les jeux de coordonnées qui suivent un M enchaînent
    /// des L (des l pour un m) ; toute autre commande se répète telle quelle.</summary>
    private static char SuiteImplicite(char lettre) => lettre switch
    {
        'M' => 'L',
        'm' => 'l',
        'Z' or 'z' => throw new NotSupportedException(
            "Des coordonnées suivent un Z sans commande : chemin SVG invalide."),
        '\0' => throw new NotSupportedException(
            "Un chemin SVG doit commencer par une commande, pas par un nombre."),
        _ => lettre,
    };

    private static bool EstSeparateur(char c) => c is ' ' or ',' or '\t' or '\n' or '\r';

    private static List<Jeu> Decouper(string d)
    {
        var jeux = new List<Jeu>();
        var i = 0;
        var lettreCourante = '\0';

        while (i < d.Length && EstSeparateur(d[i])) i++;

        while (i < d.Length)
        {
            // Le texte brut du jeu commence AVANT les séparateurs qui le
            // précèdent : c'est ce qui permet à la concaténation des textes
            // bruts de redonner la chaîne source à l'octet près.
            var debut = i;
            var sonde = i;
            while (sonde < d.Length && EstSeparateur(d[sonde])) sonde++;
            if (sonde >= d.Length) break;

            char lettre;
            bool explicite;

            if (char.IsAsciiLetter(d[sonde]))
            {
                lettre = d[sonde];
                explicite = true;
                i = sonde + 1;
            }
            else
            {
                lettre = SuiteImplicite(lettreCourante);
                explicite = false;
                i = sonde;
            }

            var debutArgs = i;
            var nombre = NombreDArguments(lettre);
            var args = new double[nombre];
            for (var k = 0; k < nombre; k++)
            {
                while (i < d.Length && EstSeparateur(d[i])) i++;
                args[k] = LireNombre(d, ref i);
            }

            jeux.Add(new Jeu(lettre, explicite, args, debut, i, debutArgs));
            lettreCourante = lettre;
        }

        return jeux;
    }

    private static double LireNombre(string d, ref int i)
    {
        var debut = i;
        if (i < d.Length && (d[i] == '+' || d[i] == '-')) i++;
        while (i < d.Length && char.IsAsciiDigit(d[i])) i++;
        if (i < d.Length && d[i] == '.')
        {
            i++;
            while (i < d.Length && char.IsAsciiDigit(d[i])) i++;
        }
        if (i < d.Length && (d[i] == 'e' || d[i] == 'E'))
        {
            var sauvegarde = i;
            i++;
            if (i < d.Length && (d[i] == '+' || d[i] == '-')) i++;
            if (i < d.Length && char.IsAsciiDigit(d[i]))
            {
                while (i < d.Length && char.IsAsciiDigit(d[i])) i++;
            }
            else
            {
                i = sauvegarde;
            }
        }

        if (i == debut || (i == debut + 1 && !char.IsAsciiDigit(d[debut])))
        {
            throw new NotSupportedException(
                $"Nombre attendu à la position {debut} du chemin « {d} ».");
        }

        return double.Parse(d[debut..i], CultureInfo.InvariantCulture);
    }
}
