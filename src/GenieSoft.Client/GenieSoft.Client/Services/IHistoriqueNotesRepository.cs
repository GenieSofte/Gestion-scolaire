using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Une ligne de l'historique d'une note (RAPPORT.md §110, lot 1F) : qui, quand, ce qui s'est passé, de quelle valeur à quelle valeur. Les valeurs et l'action viennent du journal des notes
/// (<c>JournalAuditNotes</c>) ; le nom de l'auteur est résolu depuis les comptes du poste, jamais l'identifiant technique.</summary>
public sealed record EntreeHistoriqueNote(
    Guid NoteId, Guid EleveId, string Action, decimal? AncienneValeur, decimal? NouvelleValeur, string? Motif, Guid EffectuePar, string NomAuteur, DateTime QuandUtc);

/// <summary>Lecture de l'historique des notes d'une évaluation, ou d'un seul élève. Toujours locale : le journal des notes est écrit sur le poste (puis synchronisé), l'écran le lit où qu'il soit saisi.</summary>
public interface IHistoriqueNotesRepository
{
    /// <summary>Les modifications des notes de l'évaluation (celles d'un seul élève si <paramref name="eleveId"/> est fourni), de la plus récente à la plus ancienne, au plus <paramref name="limite"/>.</summary>
    Task<IReadOnlyList<EntreeHistoriqueNote>> ObtenirHistoriqueAsync(Guid evaluationId, Guid? eleveId, int limite, CancellationToken ct);
}
