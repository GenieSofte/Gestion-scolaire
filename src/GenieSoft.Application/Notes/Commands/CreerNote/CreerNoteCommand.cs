using MediatR;

namespace GenieSoft.Application.Notes.Commands.CreerNote;

public sealed record CreerNoteCommand(Guid EtablissementId, Guid EvaluationId, Guid EleveId, decimal? Valeur, bool Absent, Guid CreePar)
    : IRequest<Guid>;
