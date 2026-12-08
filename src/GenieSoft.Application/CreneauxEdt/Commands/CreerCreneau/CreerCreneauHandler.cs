using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.CreneauxEdt.Commands.CreerCreneau;

public sealed class CreerCreneauHandler : IRequestHandler<CreerCreneauCommand, Guid>
{
    private readonly ICreneauEdtRepository _creneaux;
    private readonly IClasseRepository _classes;
    private readonly IMatiereRepository _matieres;
    private readonly IEnseignantRepository _enseignants;
    private readonly IAnneeScolaireRepository _anneesScolaires;
    private readonly IJournalAuditRepository _journalAudit;
    private readonly IUnitOfWork _uow;
    private readonly IAffectationEnseignantRepository? _affectations;

    public CreerCreneauHandler(
        ICreneauEdtRepository creneaux,
        IClasseRepository classes,
        IMatiereRepository matieres,
        IEnseignantRepository enseignants,
        IAnneeScolaireRepository anneesScolaires,
        IJournalAuditRepository journalAudit,
        IUnitOfWork uow,
        IAffectationEnseignantRepository? affectations = null)
    {
        _affectations = affectations;
        _creneaux = creneaux;
        _classes = classes;
        _matieres = matieres;
        _enseignants = enseignants;
        _anneesScolaires = anneesScolaires;
        _journalAudit = journalAudit;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerCreneauCommand request, CancellationToken ct)
    {
        var classe = await _classes.ObtenirParIdAsync(request.ClasseId, request.EtablissementId, ct);
        if (classe is null)
            throw new RessourceReferenceeIntrouvableException("classe");

        var matiere = await _matieres.ObtenirParIdAsync(request.MatiereId, request.EtablissementId, ct);
        if (matiere is null)
            throw new RessourceReferenceeIntrouvableException("matière");
        if (matiere.EstSupprime)
            throw new ErreurValidationException([$"« {matiere.Nom} » a été archivée et ne peut plus recevoir de nouveau créneau."]);

        var enseignant = await _enseignants.ObtenirParIdAsync(request.EnseignantId, request.EtablissementId, ct);
        if (enseignant is null)
            throw new RessourceReferenceeIntrouvableException("enseignant");

        var anneeScolaire = await _anneesScolaires.ObtenirParIdAsync(request.AnneeScolaireId, request.EtablissementId, ct);
        if (anneeScolaire is null)
            throw new RessourceReferenceeIntrouvableException("année scolaire");

        // Travail 23 : la matière et l'enseignant sont affectés à cette classe.
        if (_affectations is not null
            && CoherenceLiens.Creneau(
                (await _affectations.ObtenirToutesAsync(request.EtablissementId, ct)).Any(a => !a.EstSupprime && a.ClasseId == classe.Id && a.MatiereId == matiere.Id && a.EnseignantId == enseignant.Id && a.AnneeScolaireId == anneeScolaire.Id),
                $"la classe « {classe.Nom} »", matiere.Nom, $"{enseignant.Prenom} {enseignant.Nom}") is { } refus)
            throw new ErreurValidationException([refus]);

        var creneauxExistants = await _creneaux.ObtenirTousAsync(request.EtablissementId, ct);
        CreneauEdtValidateur.VerifierAbsenceDeConflit(
            creneauxExistants, request.ClasseId, request.EnseignantId, request.JourSemaine, request.AnneeScolaireId,
            request.HeureDebut, request.HeureFin, creneauIdAExclure: null, request.Salle);

        var creneau = new CreneauEdt(
            request.EtablissementId, request.ClasseId, request.MatiereId, request.EnseignantId, request.AnneeScolaireId,
            request.JourSemaine, request.HeureDebut, request.HeureFin, request.Salle);

        _creneaux.Ajouter(creneau);

        if (request.UtilisateurId is { } utilisateurId && utilisateurId != Guid.Empty)
        {
            var nouvellesValeurs = JsonSerializer.Serialize(new
            {
                creneau.ClasseId,
                creneau.MatiereId,
                creneau.EnseignantId,
                creneau.JourSemaine,
                creneau.HeureDebut,
                creneau.HeureFin,
                creneau.Salle,
            });
            _journalAudit.Ajouter(new GenieSoft.Domain.Entities.JournalAudit(
                request.EtablissementId, utilisateurId, ActionsAudit.Creation, DateTime.UtcNow,
                ModulesAudit.EmploiDuTemps, nameof(CreneauEdt), creneau.Id, null, nouvellesValeurs));
        }

        await _uow.EnregistrerAsync(ct);

        return creneau.Id;
    }
}
