using GenieSoft.Contracts.Synchronisation;
using MediatR;

namespace GenieSoft.Application.Synchronisation.Commands.PousserChangements;

public sealed record PousserChangementsCommand(
    Guid EtablissementId, Guid AppareilId, IReadOnlyList<ChangementEntrantDto> Changements)
    : IRequest<IReadOnlyList<ResultatChangementDto>>;
