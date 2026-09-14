using MediatR;

namespace GenieSoft.Application.IncidentsDisciplinaires.Queries.ObtenirIncidentsDisciplinaires;

public sealed record ObtenirIncidentsDisciplinairesQuery(Guid EtablissementId) : IRequest<IReadOnlyList<IncidentDisciplinaireDto>>;
