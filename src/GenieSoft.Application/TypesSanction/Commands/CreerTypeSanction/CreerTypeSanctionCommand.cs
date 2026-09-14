using MediatR;

namespace GenieSoft.Application.TypesSanction.Commands.CreerTypeSanction;

public sealed record CreerTypeSanctionCommand(string Code, string Libelle, bool Systeme, Guid? EtablissementId) : IRequest<Guid>;
