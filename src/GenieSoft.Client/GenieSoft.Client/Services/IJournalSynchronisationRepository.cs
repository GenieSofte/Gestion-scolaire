using System;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction de lecture du journal de synchronisation, portée uniquement par
/// <see cref="ServiceJournalSynchronisationLocal"/> (SQLite local) — pas de variante HTTP,
/// même précédent que IChangementsSortantsRepository (§32, RAPPORT.md) : sert uniquement
/// à lire l'état de CE poste, ça n'a aucun sens en ligne.</summary>
public interface IJournalSynchronisationRepository
{
    /// <summary>La synchronisation terminée la plus récente de cet établissement,
    /// ou null si aucune n'a jamais abouti sur ce poste.</summary>
    Task<DateTime?> ObtenirDerniereSynchronisationReussieAsync(CancellationToken ct);
}
