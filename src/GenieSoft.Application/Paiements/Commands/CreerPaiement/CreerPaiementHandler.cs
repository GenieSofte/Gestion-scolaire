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
        if (modePaiement.EstSupprime)
            throw new ErreurValidationException([$"« {modePaiement.Libelle} » a été archivé et ne peut plus être utilisé pour un nouveau paiement."]);

        // Audit équipe pluridisciplinaire dédié à "Enregistrer un paiement" (RAPPORT.md) : vérifie
        // l'unicité du numéro de reçu AVANT l'insertion, avec un message précis — jusqu'ici seul
        // l'index unique (etablissement_id, numero_recu) protégeait la base, et une violation
        // atterrissait dans le gestionnaire d'erreurs générique ("Cette ressource existe déjà.",
        // sans préciser quel champ). L'index reste le dernier rempart contre une vraie course.
        var recusExistants = await _recus.ObtenirTousAsync(request.EtablissementId, ct);
        if (recusExistants.Any(r => string.Equals(r.NumeroRecu.Trim(), request.NumeroRecu.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new ErreurValidationException([$"Le numéro de reçu « {request.NumeroRecu.Trim()} » est déjà utilisé. Générez-en un nouveau."]);

        var maintenant = DateTime.UtcNow;

        // Lève DomainException AVANT toute mutation si le montant dépasse le solde — surpaiement refusé (Global Constraint #6).
        if (request.Montant <= 0m || request.Montant > echeancier.Solde)
            echeancier.AppliquerPaiement(request.Montant, maintenant);
        // Finances, Travail 1a : le payé se recalcule depuis les paiements valides en base, comme à la synchronisation.
        echeancier.RecalculerPaiements(
            await _paiements.SommeValideParEcheancierAsync(echeancier.Id, request.EtablissementId, ct) + request.Montant, maintenant);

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
