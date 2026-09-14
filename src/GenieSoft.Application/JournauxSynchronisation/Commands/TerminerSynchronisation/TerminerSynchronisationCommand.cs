using MediatR;

namespace GenieSoft.Application.JournauxSynchronisation.Commands.TerminerSynchronisation;

public sealed record TerminerSynchronisationCommand(
    Guid EtablissementId, Guid JournalSynchronisationId, int EnregistrementsPousses, int EnregistrementsTires) : IRequest<Unit>;
