using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.SessionsExamen.Commands.EnregistrerResultatCandidat;

public sealed record EnregistrerResultatCandidatCommand(
    Guid EtablissementId,
    Guid SessionExamenId,
    Guid CandidatExamenId,
    ResultatExamen Resultat) : IRequest<Unit>;
