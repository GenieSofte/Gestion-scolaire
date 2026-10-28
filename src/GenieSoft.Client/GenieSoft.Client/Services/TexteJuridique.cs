using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace GenieSoft.Client.Services;

public enum TypeBlocJuridique
{
    Titre,
    Section,
    /// <summary>« ### » : sous-titre d'un chapitre du guide d'utilisation (2026-10-28).</summary>
    SousSection,
    Paragraphe,
    Puce,
    Numero,
}

public sealed record SegmentTexte(string Texte, bool Gras);

public sealed record BlocJuridique(TypeBlocJuridique Type, IReadOnlyList<SegmentTexte> Segments, string? Marqueur = null)
{
    public string TexteBrut => string.Concat(Segments.Select(s => s.Texte));
}

/// <summary>Découpe le texte d'un document légal (Juridique/*.md) en blocs à afficher. Volontairement limité à ce que ces textes
/// utilisent — « # » titre, « ## » section, « ### » sous-section (guide d'utilisation), paragraphes, « - » puces, « 1. » listes numérotées et **gras** — plutôt qu'une
/// bibliothèque Markdown complète : les textes sont écrits par GénieSoft, jamais par l'utilisateur.</summary>
public static partial class TexteJuridique
{
    [GeneratedRegex(@"^(\d+\.)\s+(.*)$")]
    private static partial Regex LigneNumerotee();

    public static IReadOnlyList<BlocJuridique> Analyser(string texte)
    {
        var blocs = new List<BlocJuridique>();
        var paragraphe = new StringBuilder();

        void TerminerParagraphe()
        {
            if (paragraphe.Length == 0) return;
            blocs.Add(new BlocJuridique(TypeBlocJuridique.Paragraphe, Segments(paragraphe.ToString())));
            paragraphe.Clear();
        }

        foreach (var ligneBrute in texte.Replace("\r\n", "\n").Split('\n'))
        {
            var ligne = ligneBrute.Trim();
            if (ligne.Length == 0)
            {
                TerminerParagraphe();
                continue;
            }

            if (ligne.StartsWith("### "))
            {
                TerminerParagraphe();
                blocs.Add(new BlocJuridique(TypeBlocJuridique.SousSection, Segments(ligne[4..])));
            }
            else if (ligne.StartsWith("## "))
            {
                TerminerParagraphe();
                blocs.Add(new BlocJuridique(TypeBlocJuridique.Section, Segments(ligne[3..])));
            }
            else if (ligne.StartsWith("# "))
            {
                TerminerParagraphe();
                blocs.Add(new BlocJuridique(TypeBlocJuridique.Titre, Segments(ligne[2..])));
            }
            else if (ligne.StartsWith("- "))
            {
                TerminerParagraphe();
                blocs.Add(new BlocJuridique(TypeBlocJuridique.Puce, Segments(ligne[2..])));
            }
            else if (LigneNumerotee().Match(ligne) is { Success: true } numero)
            {
                TerminerParagraphe();
                blocs.Add(new BlocJuridique(TypeBlocJuridique.Numero, Segments(numero.Groups[2].Value), numero.Groups[1].Value));
            }
            else
            {
                if (paragraphe.Length > 0) paragraphe.Append(' ');
                paragraphe.Append(ligne);
            }
        }

        TerminerParagraphe();
        return blocs;
    }

    /// <summary>« une **puce** importante » → « une », « puce » (gras), « importante ». Les morceaux vides sont écartés.</summary>
    private static IReadOnlyList<SegmentTexte> Segments(string texte) =>
        texte.Split("**")
            .Select((morceau, index) => new SegmentTexte(morceau, Gras: index % 2 == 1))
            .Where(s => s.Texte.Length > 0)
            .ToList();
}
