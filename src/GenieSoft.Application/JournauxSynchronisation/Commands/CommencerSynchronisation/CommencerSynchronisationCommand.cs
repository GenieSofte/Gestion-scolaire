using MediatR;

namespace GenieSoft.Application.JournauxSynchronisation.Commands.CommencerSynchronisation;

public sealed record CommencerSynchronisationCommand(Guid EtablissementId, Guid AppareilId) : IRequest<Guid>;
