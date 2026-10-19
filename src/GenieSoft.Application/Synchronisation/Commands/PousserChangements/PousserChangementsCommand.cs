using GenieSoft.Contracts.Synchronisation;
using MediatR;

namespace GenieSoft.Application.Synchronisation.Commands.PousserChangements;

public sealed record PousserChangementsCommand(
    Guid EtablissementId, Guid AppareilId, IReadOnlyList<ChangementEntrantDto> Changements, int VersionProtocole = 1,
    Guid? UtilisateurId = null, IReadOnlyList<string>? Permissions = null)
    : IRequest<IReadOnlyList<ResultatChangementDto>>;
