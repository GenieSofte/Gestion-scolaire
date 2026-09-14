using MediatR;

namespace GenieSoft.Application.JournauxSynchronisation.Queries.ObtenirJournauxSynchronisation;

public sealed record ObtenirJournauxSynchronisationQuery(Guid EtablissementId, Guid? AppareilId) : IRequest<IReadOnlyList<JournalSynchronisationDto>>;
