using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;

namespace GenieSoft.Application.Remboursements.Commands.CreerRemboursement;

/// <summary>Rend de l'argent sur le crédit d'un élève (Finances, Travail 1b). En ligne seulement : l'argent sort de la caisse, donc
/// le crédit est vérifié et le remboursement enregistré sous le verrou de l'élève, avant que le poste n'imprime la pièce.</summary>
public sealed class CreerRemboursementHandler : IRequestHandler<CreerRemboursementCommand, Guid>
{
    private readonly IRemboursementRepository _remboursements;
    private readonly IEcheancierRepository _echeanciers;
    private readonly IPaiementRepository _paiements;
    private readonly IEleveRepository _eleves;
    private readonly IModePaiementRepository _modesPaiement;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;
    private readonly IAnneeScolaireRepository? _annees;
    private readonly IVerrouEleve _verrou;

    public CreerRemboursementHandler(IRemboursementRepository remboursements, IEcheancierRepository echeanciers, IPaiementRepository paiements,
        IEleveRepository eleves, IModePaiementRepository modesPaiement, IJournalAuditRepository journalAudit, IUnitOfWork uow, IVerrouEleve verrou, IAnneeScolaireRepository? annees = null)
    {
        _remboursements = remboursements;
        _echeanciers = echeanciers;
        _paiements = paiements;
        _eleves = eleves;
        _modesPaiement = modesPaiement;
        _journalAudit = journalAudit;
        _uow = uow;
        _annees = annees;
        _verrou = verrou;
    }

    public async Task<Guid> Handle(CreerRemboursementCommand request, CancellationToken ct)
    {
        if (await _eleves.ObtenirParIdAsync(request.EleveId, request.EtablissementId, ct) is null)
            throw new RessourceReferenceeIntrouvableException("élève");
        var mode = await _modesPaiement.ObtenirParIdAsync(request.ModePaiementId, ct);
        if (mode is null || mode.EstSupprime || (!mode.Systeme && mode.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("mode de paiement");

        var remboursement = new Remboursement(request.EtablissementId, request.EleveId, request.Montant, request.Motif,
            request.DateRemboursement, request.ModePaiementId, request.NumeroPiece, request.EffectuePar);

        return await _verrou.ExecuterAsync(request.EleveId, async () =>
        {
            if (await _remboursements.NumeroExisteAsync(remboursement.NumeroPiece, request.EtablissementId, ct))
                throw new ErreurValidationException([$"Le numéro de pièce « {remboursement.NumeroPiece} » est déjà utilisé."]);
            var credit = CreditEleve.Disponible(
                await _echeanciers.ObtenirParEleveAsync(request.EleveId, request.EtablissementId, ct),
                await _paiements.SommeRembourseeParEleveAsync(request.EleveId, request.EtablissementId, ct));
            if (remboursement.Montant > credit)
                throw new ErreurValidationException([credit <= 0
                    ? "Cet élève n'a aucun crédit à rembourser."
                    : $"Le remboursement dépasse le crédit de l'élève ({Echeancier.Fcfa(credit)})."]);

            // Travail 12c : rattachée à l'année qui couvre sa date.
            if (_annees is not null)
                remboursement.RattacherAnnee(AnneeScolaire.Active(await _annees.ObtenirToutesAsync(request.EtablissementId, ct), request.DateRemboursement)?.Id);
            _remboursements.Ajouter(remboursement);
            if (request.EffectuePar is { } auteur && auteur != Guid.Empty)
                _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(request.EtablissementId, auteur, ActionsAudit.Creation, DateTime.UtcNow,
                    ModulesAudit.Remboursement, nameof(Remboursement), remboursement.Id, null,
                    JsonSerializer.Serialize(new { remboursement.EleveId, remboursement.Montant, remboursement.Motif })));
            await _uow.EnregistrerAsync(ct);
            return remboursement.Id;
        }, ct);
    }
}
