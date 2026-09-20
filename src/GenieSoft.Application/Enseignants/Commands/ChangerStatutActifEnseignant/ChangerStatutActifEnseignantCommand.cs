using MediatR;

namespace GenieSoft.Application.Enseignants.Commands.ChangerStatutActifEnseignant;

public sealed record ChangerStatutActifEnseignantCommand(Guid EtablissementId, Guid EnseignantId, bool Actif) : IRequest<Unit>;
