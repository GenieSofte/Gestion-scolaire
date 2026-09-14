using MediatR;

namespace GenieSoft.Application.Eleves.Commands.ChangerStatutEleve;

public sealed record ChangerStatutEleveCommand(Guid EtablissementId, Guid EleveId, Guid NouveauStatutId, Guid ChangePar) : IRequest<Unit>;
