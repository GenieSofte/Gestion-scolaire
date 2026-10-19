using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.CreneauxEdt.Commands.ArchiverCreneau;

public sealed class ArchiverCreneauHandler : IRequestHandler<ArchiverCreneauCommand, Unit>
{
    private readonly ICreneauEdtRepository _creneaux;
    private readonly IDateTimeProvider _horloge;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;

    public ArchiverCreneauHandler(ICreneauEdtRepository creneaux, IDateTimeProvider horloge, IJournalAuditRepository journalAudit, IUnitOfWork uow)
    {
        _creneaux = creneaux;
        _horloge = horloge;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<Unit> Handle(ArchiverCreneauCommand request, CancellationToken ct)
    {
        var creneau = await _creneaux.ObtenirParIdAsync(request.CreneauId, request.EtablissementId, ct);
        if (creneau is null)
            throw new RessourceReferenceeIntrouvableException("créneau");

        creneau.MarquerSupprime(request.UtilisateurId, _horloge.Maintenant);

        if (request.UtilisateurId is { } utilisateurId && utilisateurId != Guid.Empty)
        {
            var anciennesValeurs = JsonSerializer.Serialize(new
            {
                creneau.ClasseId,
                creneau.MatiereId,
                creneau.EnseignantId,
                creneau.JourSemaine,
            });
            _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
                request.EtablissementId, utilisateurId, ActionsAudit.Archivage, _horloge.Maintenant,
                ModulesAudit.EmploiDuTemps, nameof(CreneauEdt), creneau.Id, anciennesValeurs, null));
        }

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
