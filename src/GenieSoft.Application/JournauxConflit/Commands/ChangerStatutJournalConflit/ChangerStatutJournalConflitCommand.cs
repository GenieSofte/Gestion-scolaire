using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.JournauxConflit.Commands.ChangerStatutJournalConflit;

public sealed record ChangerStatutJournalConflitCommand(Guid EtablissementId, Guid ConflitId, StatutConflit NouveauStatut, Guid? ResoluPar) : IRequest<Unit>;
