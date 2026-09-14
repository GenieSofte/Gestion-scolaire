using MediatR;

namespace GenieSoft.Application.ElevesTuteurs.Commands.CreerEleveTuteur;

public sealed record CreerEleveTuteurCommand(
    Guid EtablissementId, Guid EleveId, Guid TuteurId, bool ContactUrgence, int? OrdrePriorite) : IRequest<Guid>;
