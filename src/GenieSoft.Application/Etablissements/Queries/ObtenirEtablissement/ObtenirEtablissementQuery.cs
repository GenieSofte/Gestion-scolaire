using MediatR;

namespace GenieSoft.Application.Etablissements.Queries.ObtenirEtablissement;

public sealed record ObtenirEtablissementQuery(Guid EtablissementId) : IRequest<EtablissementDto>;
