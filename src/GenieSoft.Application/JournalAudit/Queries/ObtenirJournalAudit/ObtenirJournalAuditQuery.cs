using MediatR;

namespace GenieSoft.Application.JournalAudit.Queries.ObtenirJournalAudit;

public sealed record ObtenirJournalAuditQuery(Guid EtablissementId) : IRequest<IReadOnlyList<JournalAuditEntreeDto>>;
