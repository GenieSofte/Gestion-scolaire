using MediatR;

namespace GenieSoft.Application.Filieres.Commands.CreerFiliere;

public sealed record CreerFiliereCommand(Guid EtablissementId, string Nom, Guid TypeFiliereId)
    : IRequest<Guid>;
