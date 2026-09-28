using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction de gestion des conflits de synchronisation, portée
/// aujourd'hui par <see cref="ServiceJournauxConflit"/> (appel HTTP réel) —
/// voir docs/superpowers/specs/2026-09-24-anomalies-synchronisation-design.md.
/// V1 « Conflits » seulement : la Quarantaine (ChangementSortant) est hors
/// périmètre explicite (attend un LocalChangementSortantRepository côté
/// Client.Data, territoire de Sidikou).</summary>
public interface IJournalConflitRepository
{
    /// <summary>Liste les conflits de synchronisation de l'établissement du
    /// poste courant, filtrés par statut si précisé (null = tous).</summary>
    Task<IReadOnlyList<JournalConflitApiDto>> ObtenirConflitsAsync(StatutConflitApi? filtre, CancellationToken ct);

    /// <summary>Change le statut d'un conflit de synchronisation (boutons
    /// "Résoudre"/"Ignorer").</summary>
    Task ChangerStatutAsync(Guid id, StatutConflitApi nouveauStatut, CancellationToken ct);
}
