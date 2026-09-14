using MediatR;

namespace GenieSoft.Application.Tuteurs.Queries.ObtenirTuteurs;

public sealed record ObtenirTuteursQuery(Guid EtablissementId) : IRequest<IReadOnlyList<TuteurDto>>;
