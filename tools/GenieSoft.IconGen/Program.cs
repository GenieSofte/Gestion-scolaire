using System.Globalization;
using System.Text;
using System.Xml.Linq;
using GenieSoft.IconGen;

// Usage : dotnet run --project tools/GenieSoft.IconGen -- <icons.svg> <Icons.axaml>
var entree = args.Length > 0 ? args[0] : "PLAN/prototype/icons.svg";
var sortie = args.Length > 1
    ? args[1]
    : "src/GenieSoft.Client/GenieSoft.Client/Resources/Icons.axaml";

var document = XDocument.Load(entree);
var svg = XNamespace.Get("http://www.w3.org/2000/svg");

double Att(XElement e, string nom, double defaut = 0) =>
    e.Attribute(nom) is { } a
        ? double.Parse(a.Value, CultureInfo.InvariantCulture)
        : defaut;

// i-user-check -> IconUserCheck
static string CleDe(string idSvg) => "Icon" + string.Concat(
    idSvg["i-".Length..].Split('-')
        .Select(m => char.ToUpperInvariant(m[0]) + m[1..]));

string ConvertirElement(XElement e) => e.Name.LocalName switch
{
    // Le « d » n'est pas recopié verbatim : Avalonia ne lit pas les commandes
    // lissées S/s et T/t comme SVG 1.1. Voir CheminSvg — la normalisation ne
    // touche que les jeux réellement divergents, le reste sort à l'octet près.
    "path" => CheminSvg.Normaliser(e.Attribute("d")!.Value.Replace('\n', ' ').Trim()),
    "line" => SvgVersGeometrie.Ligne(Att(e, "x1"), Att(e, "y1"), Att(e, "x2"), Att(e, "y2")),
    "circle" => SvgVersGeometrie.Cercle(Att(e, "cx"), Att(e, "cy"), Att(e, "r")),
    "ellipse" => SvgVersGeometrie.Ellipse(Att(e, "cx"), Att(e, "cy"), Att(e, "rx"), Att(e, "ry")),
    "rect" => SvgVersGeometrie.Rectangle(
        Att(e, "x"), Att(e, "y"), Att(e, "width"), Att(e, "height"), Att(e, "rx")),
    "polyline" => SvgVersGeometrie.Points(e.Attribute("points")!.Value, ferme: false),
    "polygon" => SvgVersGeometrie.Points(e.Attribute("points")!.Value, ferme: true),
    _ => throw new NotSupportedException($"Primitive SVG non gérée : {e.Name.LocalName}"),
};

var sb = new StringBuilder();
sb.AppendLine("""
<ResourceDictionary xmlns="https://github.com/avaloniaui"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <!-- FICHIER GÉNÉRÉ — ne pas éditer à la main.
       Source : PLAN/prototype/icons.svg
       Régénérer : dotnet run depuis le projet tools/GenieSoft.IconGen

       Les icônes se rendent AU TRAIT (design-system.css : fill:none;
       stroke:currentColor; stroke-width:1.75; linecap et linejoin ronds).
       Les clés suffixées Solid portent les éléments à remplir, jamais à tracer. -->
""");

var compteur = 0;
foreach (var symbole in document.Descendants(svg + "symbol"))
{
    var cle = CleDe(symbole.Attribute("id")!.Value);
    var traits = new List<string>();
    var pleins = new List<string>();

    foreach (var e in symbole.Elements())
    {
        var estPlein = e.Attribute("fill")?.Value == "currentColor";
        var epaisseur = e.Attribute("stroke-width")?.Value;

        if (estPlein)
        {
            pleins.Add(ConvertirElement(e));
        }
        else if (epaisseur == "2.5"
                 && e.Name.LocalName == "line"
                 && Att(e, "x1") == Att(e, "x2")
                 && Att(e, "y1") == Att(e, "y2"))
        {
            // i-server-off : deux traits de longueur nulle dont le bout rond
            // dessine un point. Un trait de longueur nulle ne se rend pas de
            // façon fiable ; on le remplace par le disque équivalent (r = 2.5/2).
            pleins.Add(SvgVersGeometrie.Cercle(Att(e, "x1"), Att(e, "y1"), 1.25));
        }
        else
        {
            traits.Add(ConvertirElement(e));
        }
    }

    if (traits.Count > 0)
    {
        sb.AppendLine($"""  <StreamGeometry x:Key="{cle}">{string.Join(" ", traits)}</StreamGeometry>""");
        compteur++;
    }
    if (pleins.Count > 0)
    {
        sb.AppendLine($"""  <StreamGeometry x:Key="{cle}Solid">{string.Join(" ", pleins)}</StreamGeometry>""");
    }
}

sb.AppendLine("</ResourceDictionary>");
File.WriteAllText(sortie, sb.ToString());
Console.WriteLine($"{compteur} icônes écrites dans {sortie}");
