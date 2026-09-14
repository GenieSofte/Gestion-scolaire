using MediatR;

namespace GenieSoft.Application.BaremesNotation.Commands.CreerBaremeNotation;

public sealed record CreerBaremeNotationCommand(decimal NoteMaximale, bool Systeme, Guid? EtablissementId, string? RegleArrondi)
    : IRequest<Guid>;
