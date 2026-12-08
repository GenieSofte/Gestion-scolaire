using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.CreneauxEdt.Commands.ModifierCreneau;

public sealed class ModifierCreneauHandler : IRequestHandler<ModifierCreneauCommand, Unit>
{
    private readonly ICreneauEdtRepository _creneaux;
    private readonly IMatiereRepository _matieres;
    private readonly IEnseignantRepository _enseignants;
    private readonly IDateTimeProvider _horloge;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;
    private readonly IAffectationEnseignantRepository? _affectations;

    public ModifierCreneauHandler(
        ICreneauEdtRepository creneaux, IMatiereRepository matieres, IEnseignantRepository enseignants,
        IDateTimeProvider horloge, IJournalAuditRepository journalAudit, IUnitOfWork uow,
        IAffectationEnseignantRepository? affectations = null)
    {
        _affectations = affectations;
        _creneaux = creneaux;
        _matieres = matieres;
        _enseignants = enseignants;
        _horloge = horloge;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierCreneauCommand request, CancellationToken ct)
    {
        var creneau = await _creneaux.ObtenirParIdAsync(request.CreneauId, request.EtablissementId, ct);
        if (creneau is null)
            throw new RessourceReferenceeIntrouvableException("créneau");

        var matiere = await _matieres.ObtenirParIdAsync(request.MatiereId, request.EtablissementId, ct);
        if (matiere is null)
            throw new RessourceReferenceeIntrouvableException("matière");
        if (matiere.EstSupprime)
            throw new ErreurValidationException([$"« {matiere.Nom} » a été archivée et ne peut plus recevoir de créneau."]);

        var enseignant = await _enseignants.ObtenirParIdAsync(request.EnseignantId, request.EtablissementId, ct);
        if (enseignant is null)
            throw new RessourceReferenceeIntrouvableException("enseignant");

        // Travail 23 : seul un changement de matière ou d'enseignant est contrôlé ; un créneau ancien garde ses valeurs.
        if (_affectations is not null && (matiere.Id != creneau.MatiereId || enseignant.Id != creneau.EnseignantId)
            && CoherenceLiens.Creneau(
                (await _affectations.ObtenirToutesAsync(request.EtablissementId, ct)).Any(a => !a.EstSupprime && a.ClasseId == creneau.ClasseId && a.MatiereId == matiere.Id && a.EnseignantId == enseignant.Id && a.AnneeScolaireId == creneau.AnneeScolaireId),
                "cette classe", matiere.Nom, $"{enseignant.Prenom} {enseignant.Nom}") is { } refus)
            throw new ErreurValidationException([refus]);

        var creneauxExistants = await _creneaux.ObtenirTousAsync(request.EtablissementId, ct);
        CreneauEdtValidateur.VerifierAbsenceDeConflit(
            creneauxExistants, creneau.ClasseId, request.EnseignantId, request.JourSemaine, creneau.AnneeScolaireId,
            request.HeureDebut, request.HeureFin, creneauIdAExclure: creneau.Id, request.Salle);

        var anciennesValeurs = JsonSerializer.Serialize(new
        {
            creneau.MatiereId,
            creneau.EnseignantId,
            creneau.JourSemaine,
            creneau.HeureDebut,
            creneau.HeureFin,
            creneau.Salle,
        });

        creneau.Modifier(request.MatiereId, request.EnseignantId, request.JourSemaine, request.HeureDebut, request.HeureFin, request.Salle, _horloge.Maintenant);

        if (request.UtilisateurId is { } utilisateurId && utilisateurId != Guid.Empty)
        {
            var nouvellesValeurs = JsonSerializer.Serialize(new
            {
                creneau.MatiereId,
                creneau.EnseignantId,
                creneau.JourSemaine,
                creneau.HeureDebut,
                creneau.HeureFin,
                creneau.Salle,
            });
            _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
                request.EtablissementId, utilisateurId, ActionsAudit.Modification, _horloge.Maintenant,
                ModulesAudit.EmploiDuTemps, nameof(CreneauEdt), creneau.Id, anciennesValeurs, nouvellesValeurs));
        }

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
