using GenieSoft.Domain.Exceptions;
using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.SynthesesFinancieres;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Recus.Commands.AnnulerRecu;

public sealed class AnnulerRecuHandler : IRequestHandler<AnnulerRecuCommand, Unit>
{
    private readonly IRecuRepository _recus;
    private readonly IPaiementRepository _paiements;
    private readonly IEcheancierRepository _echeanciers;
    private readonly ISyntheseFinanciereEleveRepository _syntheses;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;

    public AnnulerRecuHandler(
        IRecuRepository recus, IPaiementRepository paiements, IEcheancierRepository echeanciers,
        ISyntheseFinanciereEleveRepository syntheses, IJournalAuditRepository journalAudit, IUnitOfWork uow)
    {
        _recus = recus;
        _paiements = paiements;
        _echeanciers = echeanciers;
        _syntheses = syntheses;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<Unit> Handle(AnnulerRecuCommand request, CancellationToken ct)
    {
        var recu = await _recus.ObtenirParIdAsync(request.RecuId, request.EtablissementId, ct);
        if (recu is null)
            throw new RessourceReferenceeIntrouvableException("reçu");

        var maintenant = DateTime.UtcNow;

        // Lève DomainException si déjà annulé — garde-fou load-bearing contre la double-soustraction ci-dessous.
        recu.Annuler(request.MotifAnnulation, maintenant);

        // Travail 16 : un reçu peut porter plusieurs lignes ; toutes sont annulées ensemble.
        var lignes = (await _paiements.ObtenirTousAsync(request.EtablissementId, ct))
            .Where(p => !p.EstSupprime && (p.RecuId == recu.Id || p.Id == recu.PaiementId))
            .ToList();
        if (lignes.Count > 0)
        {
            foreach (var paiement in lignes.GroupBy(p => p.EcheancierId))
            {
                var echeancier = await _echeanciers.ObtenirParIdAsync(paiement.Key, request.EtablissementId, ct);
                // Finances, Travail 1a : le reçu annulé n'est pas encore enregistré, ses lignes comptent encore dans la somme.
                echeancier?.RecalculerPaiements(Math.Max(0m,
                    await _paiements.SommeValideParEcheancierAsync(paiement.Key, request.EtablissementId, ct) - paiement.Sum(p => p.Montant)), maintenant);
            }

            var tousEcheanciers = await _echeanciers.ObtenirTousAsync(request.EtablissementId, ct);
            var echeanciersEleve = tousEcheanciers.Where(e => e.EleveId == recu.EleveId).ToList();
            // Travail 1b : un paiement dont l'argent a déjà été rendu ne s'annule pas, sinon le crédit devient négatif.
            if (CreditEleve.Disponible(echeanciersEleve,
                    await _paiements.SommeRembourseeParEleveAsync(recu.EleveId, request.EtablissementId, ct)) < 0)
                throw new DomainException("Cet élève a déjà été remboursé de ce paiement : le reçu ne peut plus être annulé.");
            var (totalDu, totalPaye, soldeRestant, statut) = SyntheseFinanciereCalculateur.Calculer(echeanciersEleve);

            var synthesesExistantes = await _syntheses.ObtenirTousAsync(request.EtablissementId, ct);
            var syntheseExistante = synthesesExistantes.FirstOrDefault(s => s.EleveId == recu.EleveId);
            syntheseExistante?.Recalculer(totalDu, totalPaye, soldeRestant, statut, maintenant);
        }

        if (request.UtilisateurId is { } utilisateurId && utilisateurId != Guid.Empty)
        {
            var nouvellesValeurs = JsonSerializer.Serialize(new { request.MotifAnnulation });
            _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
                request.EtablissementId, utilisateurId, ActionsAudit.Annulation, maintenant,
                ModulesAudit.Recu, nameof(Recu), recu.Id, null, nouvellesValeurs));
        }

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
