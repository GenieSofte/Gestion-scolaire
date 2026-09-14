using MediatR;

namespace GenieSoft.Application.JournauxSynchronisation.Commands.EchouerSynchronisation;

public sealed record EchouerSynchronisationCommand(Guid EtablissementId, Guid JournalSynchronisationId) : IRequest<Unit>;
