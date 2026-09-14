using MediatR;

namespace GenieSoft.Application.JournauxConflit.Commands.CreerJournalConflit;

public sealed record CreerJournalConflitCommand(
    Guid EtablissementId, string NomTable, Guid EnregistrementId, Guid? AppareilSource1Id, Guid? AppareilSource2Id, string? DonneesConflit) : IRequest<Guid>;
