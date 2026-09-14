using MediatR;

namespace GenieSoft.Application.Notes.Queries.ObtenirNotes;

public sealed record ObtenirNotesQuery(Guid EtablissementId) : IRequest<IReadOnlyList<NoteDto>>;
