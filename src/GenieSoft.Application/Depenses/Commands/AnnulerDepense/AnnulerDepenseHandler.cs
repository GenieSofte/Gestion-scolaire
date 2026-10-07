using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Depenses.Commands.AnnulerDepense;

public sealed class AnnulerDepenseHandler : IRequestHandler<AnnulerDepenseCommand, Unit>
{
    private readonly IDepenseRepository _depenses;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;

    public AnnulerDepenseHandler(IDepenseRepository depenses, IJournalAuditRepository journalAudit, IUnitOfWork uow)
    {
        _depenses = depenses;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<Unit> Handle(AnnulerDepenseCommand request, CancellationToken ct)
    {
        var depense = await _depenses.ObtenirParIdAsync(request.DepenseId, request.EtablissementId, ct);
        if (depense is null)
            throw new RessourceReferenceeIntrouvableException("dépense");

        var maintenant = DateTime.UtcNow;

        // Lève DomainException si déjà annulée — garde-fou load-bearing, même raisonnement que Recu.Annuler.
        depense.Annuler(request.MotifAnnulation, maintenant);

        if (request.UtilisateurId is { } utilisateurId && utilisateurId != Guid.Empty)
        {
            var nouvellesValeurs = JsonSerializer.Serialize(new { request.MotifAnnulation });
            _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
                request.EtablissementId, utilisateurId, ActionsAudit.Annulation, maintenant,
                ModulesAudit.Depense, nameof(Depense), depense.Id, null, nouvellesValeurs));
        }

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
