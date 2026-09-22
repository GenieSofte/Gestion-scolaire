using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.EtablissementTypesEnseignement.Commands.ActiverTypeEnseignement;

public sealed record ActiverTypeEnseignementCommand(Guid EtablissementId, TypeEnseignement TypeEnseignement) : IRequest<Guid>;
