using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.AutorisationsSortie.Commands.ChangerStatutAutorisationSortie;

public sealed record ChangerStatutAutorisationSortieCommand(Guid EtablissementId, Guid AutorisationId, StatutAutorisationSortie NouveauStatut) : IRequest<Unit>;
