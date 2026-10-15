using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction de lecture du journal d'audit, portée aujourd'hui
/// par <see cref="ServiceJournalAudit"/> (appel HTTP réel). Introduit le
/// 2026-09-21 (rebranchement de JournalAuditView, jusque-là 9 entrées codées
/// en dur) — strictement en lecture seule, par aucun rôle (UC-016).</summary>
public interface IJournalAuditRepository
{
    /// <summary>Tout le journal, du plus récent au plus ancien (usage historique : l'encart « Activité récente » n'en lit que quelques entrées).</summary>
    Task<IReadOnlyList<JournalAuditEntreeApiDto>> ObtenirJournalAuditAsync(CancellationToken ct);

    /// <summary>Une page du journal selon les critères donnés (RAPPORT.md §102, lot 1C) : filtrée et paginée par la base, jamais chargée en entier en mémoire.</summary>
    Task<PageJournal> ObtenirPageAsync(FiltreJournal filtre, int page, int taillePage, CancellationToken ct);

    /// <summary>Les auteurs, modules et actions réellement présents dans le journal, pour alimenter les filtres.</summary>
    Task<OptionsFiltreJournal> ObtenirOptionsFiltreAsync(CancellationToken ct);
}
