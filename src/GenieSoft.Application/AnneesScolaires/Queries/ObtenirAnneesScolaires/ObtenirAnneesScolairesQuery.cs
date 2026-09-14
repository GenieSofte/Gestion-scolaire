using MediatR;

namespace GenieSoft.Application.AnneesScolaires.Queries.ObtenirAnneesScolaires;

public sealed record ObtenirAnneesScolairesQuery(Guid EtablissementId) : IRequest<IReadOnlyList<AnneeScolaireDto>>;
