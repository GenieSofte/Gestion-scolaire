using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Notes.Queries.ObtenirNotes;

public sealed class ObtenirNotesHandler : IRequestHandler<ObtenirNotesQuery, IReadOnlyList<NoteDto>>
{
    private readonly INoteRepository _notes;

    public ObtenirNotesHandler(INoteRepository notes) => _notes = notes;

    public async Task<IReadOnlyList<NoteDto>> Handle(ObtenirNotesQuery request, CancellationToken ct)
    {
        var notes = await _notes.ObtenirToutesAsync(request.EtablissementId, ct);
        return notes
            .Select(n => new NoteDto(n.Id, n.EvaluationId, n.EleveId, n.Valeur, n.Absent, n.Neutralisee, n.MotifNeutralisation))
            .ToList();
    }
}
