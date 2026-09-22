using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des opérations sur les notes, portée soit par
/// <see cref="ServiceNotes"/> (appels HTTP réels) soit par
/// <see cref="ServiceNotesLocal"/> (SQLite local, source de vérité
/// hors-ligne). ObtenirNotesAsync retourne toutes les notes de
/// l'établissement — le filtrage par évaluation se fait côté appelant.</summary>
public interface INoteRepository
{
    Task<IReadOnlyList<NoteApiDto>> ObtenirNotesAsync(CancellationToken ct);
    Task<Guid> CreerNoteAsync(CreerNoteApiRequest requete, CancellationToken ct);
    Task ModifierNoteAsync(Guid id, ModifierNoteApiRequest requete, CancellationToken ct);

    /// <summary>Enregistre plusieurs notes en une seule opération (grille de saisie) — crée
    /// celles qui n'existent pas encore, modifie celles qui existent déjà.</summary>
    Task EnregistrerNotesLotAsync(IReadOnlyList<NoteLotItemApiRequest> notes, CancellationToken ct);
}
