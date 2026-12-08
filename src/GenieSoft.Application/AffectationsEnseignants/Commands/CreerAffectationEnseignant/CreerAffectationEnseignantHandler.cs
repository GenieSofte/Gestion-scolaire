using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.AffectationsEnseignants.Commands.CreerAffectationEnseignant;

public sealed class CreerAffectationEnseignantHandler : IRequestHandler<CreerAffectationEnseignantCommand, Guid>
{
    private readonly IAffectationEnseignantRepository _affectations;
    private readonly IEnseignantRepository _enseignants;
    private readonly IClasseRepository _classes;
    private readonly IMatiereRepository _matieres;
    private readonly IAnneeScolaireRepository _anneesScolaires;
    private readonly IUnitOfWork _uow;
    private readonly IEnseignantMatiereRepository? _enseignantsMatieres;

    public CreerAffectationEnseignantHandler(
        IAffectationEnseignantRepository affectations,
        IEnseignantRepository enseignants,
        IClasseRepository classes,
        IMatiereRepository matieres,
        IAnneeScolaireRepository anneesScolaires,
        IUnitOfWork uow,
        IEnseignantMatiereRepository? enseignantsMatieres = null)
    {
        _enseignantsMatieres = enseignantsMatieres;
        _affectations = affectations;
        _enseignants = enseignants;
        _classes = classes;
        _matieres = matieres;
        _anneesScolaires = anneesScolaires;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerAffectationEnseignantCommand request, CancellationToken ct)
    {
        var enseignant = await _enseignants.ObtenirParIdAsync(request.EnseignantId, request.EtablissementId, ct);
        if (enseignant is null)
            throw new RessourceReferenceeIntrouvableException("enseignant");

        var classe = await _classes.ObtenirParIdAsync(request.ClasseId, request.EtablissementId, ct);
        if (classe is null)
            throw new RessourceReferenceeIntrouvableException("classe");

        var matiere = await _matieres.ObtenirParIdAsync(request.MatiereId, request.EtablissementId, ct);
        if (matiere is null)
            throw new RessourceReferenceeIntrouvableException("matière");
        if (matiere.EstSupprime)
            throw new ErreurValidationException([$"« {matiere.Nom} » a été archivée et ne peut plus être affectée à une classe."]);

        var anneeScolaire = await _anneesScolaires.ObtenirParIdAsync(request.AnneeScolaireId, request.EtablissementId, ct);
        if (anneeScolaire is null)
            throw new RessourceReferenceeIntrouvableException("année scolaire");

        // Travail 23 : la classe est de cette année et l'enseignant a la matière dans sa fiche.
        var enseigne = _enseignantsMatieres is null
            || (await _enseignantsMatieres.ObtenirParEnseignantAsync(enseignant.Id, request.EtablissementId, ct)).Any(m => m.MatiereId == matiere.Id && !m.EstSupprime);
        if (CoherenceLiens.Affectation(classe.AnneeScolaireId, request.AnneeScolaireId, classe.Nom, enseigne, $"{enseignant.Prenom} {enseignant.Nom}", matiere.Nom) is { } refus)
            throw new ErreurValidationException([refus]);

        var affectation = new AffectationEnseignant(
            request.EtablissementId,
            request.EnseignantId,
            request.ClasseId,
            request.MatiereId,
            request.AnneeScolaireId,
            request.Coefficient,
            request.HeuresParSemaine,
            request.ProfesseurPrincipal);

        _affectations.Ajouter(affectation);
        await _uow.EnregistrerAsync(ct);

        return affectation.Id;
    }
}
