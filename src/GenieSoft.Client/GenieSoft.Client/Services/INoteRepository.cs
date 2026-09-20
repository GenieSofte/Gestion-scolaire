using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les notes, portée aujourd'hui par
/// <see cref="ServiceNotes"/> (appels HTTP réels) — permet de brancher plus
/// tard un repository local (SQLite) sans changer les ViewModels qui en
/// dépendent.</summary>
public interface INoteRepository
{
    Task<IReadOnlyList<NoteApiDto>> ObtenirNotesAsync(CancellationToken ct);
    Task EnregistrerNotesLotAsync(IReadOnlyList<NoteLotItemApiRequest> notes, CancellationToken ct);
}
