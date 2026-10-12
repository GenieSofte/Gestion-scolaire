using MediatR;

namespace GenieSoft.Application.Appareils.Queries.ObtenirStatutLicenceAppareil;

public sealed record ObtenirStatutLicenceAppareilQuery(Guid AppareilId, Guid EtablissementId) : IRequest<StatutLicenceAppareilDto>;
