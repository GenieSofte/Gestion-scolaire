using MediatR;

namespace GenieSoft.Application.ElevesTuteurs.Queries.ObtenirElevesTuteurs;

public sealed record ObtenirElevesTuteursQuery(Guid EtablissementId) : IRequest<IReadOnlyList<EleveTuteurDto>>;
