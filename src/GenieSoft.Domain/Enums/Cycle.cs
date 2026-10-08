namespace GenieSoft.Domain.Enums;

public enum Cycle
{
    Primaire,
    College,
    Lycee,

    /// <summary>Ajouté le 2026-10-08 (RAPPORT.md §73, retour utilisateur) —
    /// toujours en DERNIÈRE position : la colonne "cycle" est stockée en
    /// string (HasConversion&lt;string&gt;, voir EtablissementCycleActifConfiguration/
    /// ClasseConfiguration/NiveauClasseConfiguration), mais CycleApi
    /// (Client.Services) sérialise cet enum en entier côté client — un
    /// ajout au milieu décalerait les valeurs numériques déjà en usage.
    /// L'ordre d'AFFICHAGE (Jardin d'enfants avant Primaire) est géré
    /// séparément, côté vue, et n'a pas à correspondre à cet ordre.</summary>
    Prescolaire
}
