using MediatR;

namespace GenieSoft.Application.EtablissementTypesEnseignement.Queries.ObtenirTypesEnseignementActifs;

public sealed record ObtenirTypesEnseignementActifsQuery(Guid EtablissementId) : IRequest<IReadOnlyList<TypeEnseignementActifDto>>;
