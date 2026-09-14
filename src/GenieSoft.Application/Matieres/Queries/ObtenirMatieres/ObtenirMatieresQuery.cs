using MediatR;

namespace GenieSoft.Application.Matieres.Queries.ObtenirMatieres;

public sealed record ObtenirMatieresQuery(Guid EtablissementId) : IRequest<IReadOnlyList<MatiereDto>>;
