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
    Task<IReadOnlyList<JournalAuditEntreeApiDto>> ObtenirJournalAuditAsync(CancellationToken ct);
}
