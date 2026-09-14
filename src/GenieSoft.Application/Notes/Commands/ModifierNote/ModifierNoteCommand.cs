using MediatR;

namespace GenieSoft.Application.Notes.Commands.ModifierNote;

public sealed record ModifierNoteCommand(Guid EtablissementId, Guid NoteId, decimal? NouvelleValeur, bool Absent, string? Motif, Guid ModifiePar)
    : IRequest<Unit>;
