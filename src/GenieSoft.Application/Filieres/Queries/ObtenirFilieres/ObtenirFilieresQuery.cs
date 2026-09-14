using MediatR;

namespace GenieSoft.Application.Filieres.Queries.ObtenirFilieres;

public sealed record ObtenirFilieresQuery(Guid EtablissementId) : IRequest<IReadOnlyList<FiliereDto>>;
