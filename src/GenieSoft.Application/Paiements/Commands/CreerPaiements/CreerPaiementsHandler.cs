using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.SynthesesFinancieres;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.Paiements.Commands.CreerPaiements;

/// <summary>Point 13.1 de l'audit — paiement groupé, transactionnel (tout ou
/// rien) : toutes les lignes sont validées AVANT qu'aucun <see cref="Paiement"/>
/// ne soit créé (échéancier introuvable/n'appartenant pas à l'élève, surpaiement,
/// numéro de reçu en doublon), pour qu'un seul échec annule l'opération entière.
/// La synthèse financière de l'élève n'est recalculée QU'UNE FOIS, après
/// l'application de tous les paiements — jamais une fois par ligne (inutile et
/// donnerait un résultat intermédiaire incorrect si une ligne ultérieure échouait).</summary>
public sealed class CreerPaiementsHandler : IRequestHandler<CreerPaiementsCommand, IReadOnlyList<Guid>>
{
    private readonly IPaiementRepository _paiements;
    private readonly IRecuRepository _recus;
    private readonly IEcheancierRepository _echeanciers;
    private readonly IEleveRepository _eleves;
    private readonly IModePaiementRepository _modesPaiement;
    private readonly ISyntheseFinanciereEleveRepository _syntheses;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;

    public CreerPaiementsHandler(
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

    public async Task<IReadOnlyList<Guid>> Handle(CreerPaiementsCommand request, CancellationToken ct)
    {
        var eleve = await _eleves.ObtenirParIdAsync(request.EleveId, request.EtablissementId, ct);
        if (eleve is null)
            throw new RessourceReferenceeIntrouvableException("élève");

        var modePaiement = await _modesPaiement.ObtenirParIdAsync(request.ModePaiementId, ct);
        if (modePaiement is null || (!modePaiement.Systeme && modePaiement.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("mode de paiement");
        if (modePaiement.EstSupprime)
            throw new ErreurValidationException([$"« {modePaiement.Libelle} » a été archivé et ne peut plus être utilisé pour un nouveau paiement."]);

        // Travail 16 : un seul reçu pour tout le lot, au numéro de la première ligne.
        var numero = request.Lignes[0].NumeroRecu.Trim();
        var recusExistants = await _recus.ObtenirTousAsync(request.EtablissementId, ct);
        var erreurs = new List<string>();
        if (recusExistants.Any(r => string.Equals(r.NumeroRecu.Trim(), numero, StringComparison.OrdinalIgnoreCase)))
            erreurs.Add($"Le numéro de reçu « {numero} » est déjà utilisé. Générez-en un nouveau.");
        if (request.Lignes.Select(l => l.EcheancierId).Distinct().Count() != request.Lignes.Count)
            erreurs.Add("Une même échéance apparaît deux fois dans ce paiement.");
        var lignesValidees = new List<(Echeancier Echeancier, PaiementLigneItem Item)>();

        foreach (var item in request.Lignes)
        {
            var echeancier = await _echeanciers.ObtenirParIdAsync(item.EcheancierId, request.EtablissementId, ct);
            if (echeancier is null)
            {
                erreurs.Add("Un des échéanciers sélectionnés est introuvable.");
                continue;
            }
            if (echeancier.EleveId != request.EleveId)
            {
                erreurs.Add("L'élève du paiement doit correspondre à l'élève de l'échéancier.");
                continue;
            }
            if (item.Montant > echeancier.Solde)
            {
                erreurs.Add($"Le montant dépasse le reste dû de l'échéance ({echeancier.Solde:N0} FCFA).");
                continue;
            }

            lignesValidees.Add((echeancier, item));
        }

        if (erreurs.Count > 0)
            throw new ErreurValidationException(erreurs);

        var maintenant = DateTime.UtcNow;
        var idsCrees = new List<Guid>();
        Recu? recu = null;

        foreach (var (echeancier, item) in lignesValidees)
        {
            // Lève DomainException AVANT toute mutation si le montant dépasse le solde — surpaiement
            // refusé (déjà revérifié ci-dessus, mais Echeancier.AppliquerPaiement reste la garde de
            // dernier ressort, celle qui compte réellement — même défense en profondeur que
            // CreerPaiementHandler).
            if (item.Montant <= 0m || item.Montant > echeancier.Solde)
                echeancier.AppliquerPaiement(item.Montant, maintenant);
            // Finances, Travail 1a : recalcul depuis les paiements valides en base, plus ceux de ce lot déjà comptés.
            var dejaDansLeLot = lignesValidees.TakeWhile(l => !ReferenceEquals(l.Item, item)).Where(l => l.Echeancier.Id == echeancier.Id).Sum(l => l.Item.Montant);
            echeancier.RecalculerPaiements(
                await _paiements.SommeValideParEcheancierAsync(echeancier.Id, request.EtablissementId, ct) + dejaDansLeLot + item.Montant, maintenant);

            var paiement = new Paiement(
                request.EtablissementId, request.EleveId, item.EcheancierId, item.Montant, request.DatePaiement,
                request.ModePaiementId, item.ReferenceTransaction, request.EnregistrePar);
            _paiements.Ajouter(paiement);

            if (recu is null)
            {
                recu = new Recu(request.EtablissementId, numero, request.EleveId, paiement.Id,
                    lignesValidees.Sum(l => l.Item.Montant), item.MotifRecu, request.DatePaiement, request.EnregistrePar);
                _recus.Ajouter(recu);
            }
            paiement.LierRecu(recu.Id, maintenant);

            idsCrees.Add(paiement.Id);
        }

        if (request.EnregistrePar is { } enregistrePar && enregistrePar != Guid.Empty)
        {
            var nouvellesValeurs = JsonSerializer.Serialize(new
            {
                request.EleveId,
                NombrePaiements = idsCrees.Count,
                MontantTotal = lignesValidees.Sum(l => l.Item.Montant),
            });
            _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
                request.EtablissementId, enregistrePar, ActionsAudit.Creation, maintenant,
                ModulesAudit.Paiement, nameof(Paiement), null, null, nouvellesValeurs));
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

        return idsCrees;
    }
}
