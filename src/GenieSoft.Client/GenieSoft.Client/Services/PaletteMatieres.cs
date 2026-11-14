using System;
using System.Collections.Generic;
using System.Linq;

namespace GenieSoft.Client.Services;

/// <summary>Couleurs d'une matière, en « #RRGGBB » pour être reprises telles quelles par l'écran et les exports
/// (PDF, Excel, Word). Accent : barre de 4 px ; Teinte : fond du bloc ; Encre : texte (≥ 4,5:1 sur Teinte,
/// vérifié par PaletteMatieresTests). Les variantes « Sombre » valent pour le thème sombre.</summary>
public sealed record CouleurMatiere(
    string Nom,
    string Accent, string Teinte, string Encre,
    string AccentSombre, string TeinteSombre, string EncreSombre)
{
    public (string Accent, string Teinte, string Encre) PourTheme(bool sombre) =>
        sombre ? (AccentSombre, TeinteSombre, EncreSombre) : (Accent, Teinte, Encre);
}

/// <summary>Palette de 12 couleurs de matières accordée au vert sauge (#2D6A4F) et au miel (#E9C46A).
/// Classe pure, sans Avalonia : partagée entre l'emploi du temps et ses exports.</summary>
public static class PaletteMatieres
{
    public static IReadOnlyList<CouleurMatiere> Couleurs { get; } =
    [
        new("Sauge",        "#2D6A4F", "#EAF2ED", "#1E4636", "#6FB592", "#1F3A2E", "#CFE6D9"),
        new("Bleu ardoise", "#4A6A8A", "#E8EEF4", "#233A52", "#8AA9C8", "#22313F", "#D2DFEC"),
        new("Terracotta",   "#B5603F", "#F8EAE3", "#5E2A17", "#D98A6A", "#3D251C", "#F0D2C4"),
        new("Miel",         "#E9C46A", "#FBF3E0", "#5C4415", "#E9C46A", "#3A3020", "#F2DFAF"),
        new("Prune",        "#7D4E77", "#F3EAF2", "#46243F", "#B88AB2", "#33222F", "#E6D0E2"),
        new("Sarcelle",     "#2F7F7F", "#E3F2F1", "#164545", "#5FB3B0", "#1C3535", "#C7E6E4"),
        new("Ocre",         "#B8862B", "#F7EEDC", "#563C0E", "#D6A851", "#3A2F1A", "#EEDCB4"),
        new("Rose ancien",  "#B5707E", "#F7E9EC", "#5B2A35", "#D697A4", "#3A2429", "#F0D3D9"),
        new("Olive",        "#6B7A2E", "#EFF2E1", "#353D12", "#A3B25E", "#2B2F1A", "#DCE3BF"),
        new("Indigo",       "#4B4F9A", "#ECECF7", "#262A5C", "#8C90D6", "#24253D", "#D5D6F0"),
        new("Corail",       "#D9725A", "#FBECE7", "#6A2A1C", "#E8957F", "#3F2520", "#F5D2C9"),
        new("Gris-bleu",    "#6B7B8C", "#EDF0F3", "#2E3A46", "#9DAAB8", "#283038", "#D6DEE6"),
    ];

    /// <summary>Index stable d'une matière (FNV-1a sur les octets du Guid) : identique d'un lancement et d'une
    /// machine à l'autre, contrairement à string.GetHashCode.</summary>
    public static int IndexPour(Guid matiereId)
    {
        var hash = 2166136261u;
        foreach (var octet in matiereId.ToByteArray()) hash = (hash ^ octet) * 16777619u;
        return (int)(hash % (uint)Couleurs.Count);
    }

    public static CouleurMatiere Pour(Guid matiereId) => Couleurs[IndexPour(matiereId)];

    /// <summary>Couleurs des matières d'une même grille : chaque matière part de son index stable ; en cas de
    /// collision (matières traitées par Id trié), elle prend la couleur libre suivante. Aucun doublon tant que la
    /// grille compte au plus 12 matières ; au-delà, les couleurs se répètent.</summary>
    public static IReadOnlyDictionary<Guid, CouleurMatiere> PourGrille(IEnumerable<Guid> matiereIds)
    {
        var resultat = new Dictionary<Guid, CouleurMatiere>();
        var prises = new bool[Couleurs.Count];
        foreach (var id in matiereIds.Distinct().Order())
        {
            var index = IndexPour(id);
            for (var essai = 0; essai < prises.Length && prises[index]; essai++) index = (index + 1) % prises.Length;
            prises[index] = true;
            resultat[id] = Couleurs[index];
        }

        return resultat;
    }
}
