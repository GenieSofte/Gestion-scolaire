using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.JournalAudit.Queries.ObtenirJournalAudit;

public sealed class ObtenirJournalAuditHandler : IRequestHandler<ObtenirJournalAuditQuery, IReadOnlyList<JournalAuditEntreeDto>>
{
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUtilisateurRepository _utilisateurs;

    public ObtenirJournalAuditHandler(IJournalAuditRepository journalAudit, IUtilisateurRepository utilisateurs)
    {
        _journalAudit = journalAudit;
        _utilisateurs = utilisateurs;
    }

    public async Task<IReadOnlyList<JournalAuditEntreeDto>> Handle(ObtenirJournalAuditQuery request, CancellationToken ct)
    {
        var entrees = await _journalAudit.ObtenirTousAsync(request.EtablissementId, ct);
        var utilisateurs = await _utilisateurs.ObtenirTousAsync(request.EtablissementId, ct);
        var nomsParId = utilisateurs.ToDictionary(u => u.Id, u => u.NomComplet);

        return entrees
            .Select(e => new JournalAuditEntreeDto(
                e.Id, e.Horodatage, nomsParId.GetValueOrDefault(e.UtilisateurId, "Utilisateur inconnu"), e.Action, e.Module, e.TypeEntite))
            .ToList();
    }
}
