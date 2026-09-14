using GenieSoft.Application.Common.Exceptions;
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
    private readonly IUnitOfWork _uow;

    public CreerCreneauHandler(
        ICreneauEdtRepository creneaux,
        IClasseRepository classes,
        IMatiereRepository matieres,
        IEnseignantRepository enseignants,
        IAnneeScolaireRepository anneesScolaires,
        IUnitOfWork uow)
    {
        _creneaux = creneaux;
        _classes = classes;
        _matieres = matieres;
        _enseignants = enseignants;
        _anneesScolaires = anneesScolaires;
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

        var enseignant = await _enseignants.ObtenirParIdAsync(request.EnseignantId, request.EtablissementId, ct);
        if (enseignant is null)
            throw new RessourceReferenceeIntrouvableException("enseignant");

        var anneeScolaire = await _anneesScolaires.ObtenirParIdAsync(request.AnneeScolaireId, request.EtablissementId, ct);
        if (anneeScolaire is null)
            throw new RessourceReferenceeIntrouvableException("année scolaire");

        var creneauxExistants = await _creneaux.ObtenirTousAsync(request.EtablissementId, ct);
        CreneauEdtValidateur.VerifierAbsenceDeConflit(
            creneauxExistants, request.ClasseId, request.EnseignantId, request.JourSemaine, request.AnneeScolaireId,
            request.HeureDebut, request.HeureFin, creneauIdAExclure: null);

        var creneau = new CreneauEdt(
            request.EtablissementId, request.ClasseId, request.MatiereId, request.EnseignantId, request.AnneeScolaireId,
            request.JourSemaine, request.HeureDebut, request.HeureFin, request.Salle);

        _creneaux.Ajouter(creneau);
        await _uow.EnregistrerAsync(ct);

        return creneau.Id;
    }
}
