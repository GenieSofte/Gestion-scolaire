using MediatR;

namespace GenieSoft.Application.TypesFilieres.Commands.CreerTypeFiliere;

public sealed record CreerTypeFiliereCommand(string Code, string Nom, bool Systeme, Guid? EtablissementId)
    : IRequest<Guid>;
