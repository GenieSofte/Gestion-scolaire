using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.SynthesesFinancieres;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Paiements.Commands.CreerPaiement;

public sealed class CreerPaiementHandler : IRequestHandler<CreerPaiementCommand, Guid>
{
    private readonly IPaiementRepository _paiements;
    private readonly IRecuRepository _recus;
    private readonly IEcheancierRepository _echeanciers;
    private readonly IEleveRepository _eleves;
    private readonly IModePaiementRepository _modesPaiement;
    private readonly ISyntheseFinanciereEleveRepository _syntheses;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;

    public CreerPaiementHandler(
        IPaiementRepository paiements, IRecuRepository recus, IEcheancierRepository echeanciers, IEleveRepository eleves,
        IModePaiementRepository modesPaiement, ISyntheseFinanciereEleveRepository syntheses, IJournalAuditRepository journalAudit,
        IUnitOfWork uow)
    {
        _paiements = paiements;
        _recus = recus;
        _echeanciers = echeanciers;
        _eleves = eleves;
        _modesPaiement = modesPaiement;
        _syntheses = syntheses;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerPaiementCommand request, CancellationToken ct)
    {
        var eleve = await _eleves.ObtenirParIdAsync(request.EleveId, request.EtablissementId, ct);
        if (eleve is null)
            throw new RessourceReferenceeIntrouvableException("élève");

        var echeancier = await _echeanciers.ObtenirParIdAsync(request.EcheancierId, request.EtablissementId, ct);
        if (echeancier is null)
            throw new RessourceReferenceeIntrouvableException("échéancier");

        if (echeancier.EleveId != request.EleveId)
            throw new ErreurValidationException(new[] { "L'élève du paiement doit correspondre à l'élève de l'échéancier." });

        var modePaiement = await _modesPaiement.ObtenirParIdAsync(request.ModePaiementId, ct);
        if (modePaiement is null || (!modePaiement.Systeme && modePaiement.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("mode de paiement");

        var maintenant = DateTime.UtcNow;

        // Lève DomainException AVANT toute mutation si le montant dépasse le solde — surpaiement refusé (Global Constraint #6).
        echeancier.AppliquerPaiement(request.Montant, maintenant);

        var paiement = new Paiement(request.EtablissementId, request.EleveId, request.EcheancierId, request.Montant, request.DatePaiement, request.ModePaiementId, request.ReferenceTransaction, request.EnregistrePar);
        _paiements.Ajouter(paiement);

        var recu = new Recu(request.EtablissementId, request.NumeroRecu, request.EleveId, paiement.Id, request.Montant, request.MotifRecu, request.DatePaiement, request.EnregistrePar);
        _recus.Ajouter(recu);
        paiement.LierRecu(recu.Id, maintenant);

        if (request.EnregistrePar is { } enregistrePar && enregistrePar != Guid.Empty)
        {
            var nouvellesValeurs = JsonSerializer.Serialize(new
            {
                paiement.Montant,
                paiement.EleveId,
                paiement.EcheancierId,
            });
            _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
                request.EtablissementId, enregistrePar, ActionsAudit.Creation, maintenant,
                ModulesAudit.Paiement, nameof(Paiement), paiement.Id, null, nouvellesValeurs));
        }

        var tousEcheanciers = await _echeanciers.ObtenirTousAsync(request.EtablissementId, ct);
        var echeanciersEleve = tousEcheanciers.Where(e => e.EleveId == request.EleveId).ToList();
        var (totalDu, totalPaye, soldeRestant, statut) = SyntheseFinanciereCalculateur.Calculer(echeanciersEleve);

        var synthesesExistantes = await _syntheses.ObtenirTousAsync(request.EtablissementId, ct);
        var syntheseExistante = synthesesExistantes.FirstOrDefault(s => s.EleveId == request.EleveId);
        if (syntheseExistante is null)
            _syntheses.Ajouter(new SyntheseFinanciereEleve(request.EtablissementId, request.EleveId, totalDu, totalPaye, soldeRestant, statut));
        else
            syntheseExistante.Recalculer(totalDu, totalPaye, soldeRestant, statut, maintenant);

        await _uow.EnregistrerAsync(ct);

        return paiement.Id;
    }
}
