using System;

namespace GenieSoft.Client.Services;

/// <summary>L'écran d'où l'on ouvre un écran de détail (fiche, reçu…) : son bouton « Retour » et le premier maillon de son fil
/// d'Ariane y ramènent, au lieu d'une liste fixe (RAPPORT.md §114 pour le bulletin, généralisé le 2026-10-27).
/// <paramref name="PreparerRetour"/> repose, juste avant le retour, le contexte dont l'écran d'origine a besoin pour se
/// reconstruire (ex. la fiche élève attend son élève dans <see cref="ContexteFicheEleve"/>).</summary>
public sealed record OrigineNavigation(string Route, string Libelle, Action? PreparerRetour = null)
{
    public string LibelleRetour => $"Retour à {Libelle}";
}
