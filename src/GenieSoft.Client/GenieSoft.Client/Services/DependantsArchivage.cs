using System;
using System.Collections.Generic;
using System.Linq;

namespace GenieSoft.Client.Services;

/// <summary>Un type d'élément qui dépend de ce qu'on veut archiver (« 12 classes »).</summary>
public sealed record ElementDependant(string Singulier, string Pluriel, int Nombre);

/// <summary>Ce qui s'oppose à l'archivage d'une année, d'une période, d'un niveau, d'un type d'évaluation ou d'une filière
/// (RAPPORT.md §96, Phase 1). Archiver un élément encore utilisé laissait des classes, des évaluations ou des tarifs pointer vers un
/// élément disparu des listes : le refus est désormais expliqué, chiffres à l'appui.</summary>
public sealed class DependantsArchivage
{
    public static DependantsArchivage Aucun { get; } = new([]);

    public IReadOnlyList<ElementDependant> Elements { get; }

    public DependantsArchivage(IEnumerable<ElementDependant> elements) =>
        Elements = elements.Where(e => e.Nombre > 0).ToList();

    public bool EstBloquant => Elements.Count > 0;

    /// <summary>« 12 classes, 340 inscriptions et 18 autres éléments ».</summary>
    public string Enumeration()
    {
        var morceaux = Elements.Select(e => $"{e.Nombre} {(e.Nombre > 1 ? e.Pluriel : e.Singulier)}").ToList();
        return morceaux.Count switch
        {
            0 => string.Empty,
            1 => morceaux[0],
            _ => string.Join(", ", morceaux.Take(morceaux.Count - 1)) + " et " + morceaux[^1],
        };
    }

    public string MessageAnnee(string libelle) =>
        $"{libelle} contient {Enumeration()} : elle ne peut pas être archivée.";

    public string MessagePeriode(string nom) =>
        $"La période {nom} contient {Enumeration()} : elle ne peut pas être archivée.";

    public string MessageNiveau(string nom) =>
        $"Le niveau {nom} est utilisé par {Enumeration()} : il ne peut pas être archivé.";

    public string MessageTypeEvaluation(string libelle) =>
        $"Le type « {libelle} » est utilisé par {Enumeration()} : il ne peut pas être archivé. Vous pouvez en modifier le libellé.";

    public string MessageFiliere(string nom) =>
        $"La filière {nom} est utilisée par {Enumeration()} : elle ne peut pas être archivée.";
}
