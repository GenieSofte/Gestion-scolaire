using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.AnneesScolaires.Commands.ChangerStatutAnneeScolaire;

public sealed class ChangerStatutAnneeScolaireHandler : IRequestHandler<ChangerStatutAnneeScolaireCommand, Unit>
{
    private readonly IAnneeScolaireRepository _annees;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ChangerStatutAnneeScolaireHandler(IAnneeScolaireRepository annees, IJournalAuditRepository journalAudit, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _annees = annees;
        _journalAudit = journalAudit;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ChangerStatutAnneeScolaireCommand request, CancellationToken ct)
    {
        var toutes = await _annees.ObtenirToutesAsync(request.EtablissementId, ct);
        var annee = toutes.FirstOrDefault(a => a.Id == request.AnneeScolaireId && !a.EstSupprime)
            ?? throw new RessourceReferenceeIntrouvableException("annee_scolaire");
        var autreEnCours = toutes.Any(a => a.Id != annee.Id && !a.EstSupprime && a.Statut == StatutAnneeScolaire.EnCours);
        var avant = annee.Statut;
        var maintenant = _horloge.Maintenant;

        switch (request.Action)
        {
            case ActionAnneeScolaire.Ouvrir: annee.Ouvrir(autreEnCours, maintenant); break;
            case ActionAnneeScolaire.Cloturer: annee.Cloturer(maintenant); break;
            case ActionAnneeScolaire.Rouvrir: annee.Rouvrir(request.Motif!, autreEnCours, maintenant); break;
        }

        if (annee.Statut != avant && request.UtilisateurId is { } utilisateurId && utilisateurId != Guid.Empty)
            _journalAudit.Ajouter(new Domain.Entities.JournalAudit(request.EtablissementId, utilisateurId, ActionsAudit.Modification, maintenant,
                ModulesAudit.Academique, nameof(AnneeScolaire), annee.Id,
                JsonSerializer.Serialize(new { Statut = avant.ToString() }),
                JsonSerializer.Serialize(new { Statut = annee.Statut.ToString(), request.Motif })));

        await _uow.EnregistrerAsync(ct);
        return Unit.Value;
    }
}
