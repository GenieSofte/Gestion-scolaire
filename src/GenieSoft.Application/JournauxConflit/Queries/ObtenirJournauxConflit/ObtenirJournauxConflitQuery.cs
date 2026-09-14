using GenieSoft.Domain.Enums;
using MediatR;

namespace GenieSoft.Application.JournauxConflit.Queries.ObtenirJournauxConflit;

public sealed record ObtenirJournauxConflitQuery(Guid EtablissementId, StatutConflit? Statut) : IRequest<IReadOnlyList<JournalConflitDto>>;
