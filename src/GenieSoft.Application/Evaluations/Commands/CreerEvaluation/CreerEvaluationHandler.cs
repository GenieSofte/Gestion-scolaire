using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;

namespace GenieSoft.Application.Evaluations.Commands.CreerEvaluation;

public sealed class CreerEvaluationHandler : IRequestHandler<CreerEvaluationCommand, Guid>
{
    private readonly IEvaluationRepository _evaluations;
    private readonly IPeriodeNotationRepository _periodes;
    private readonly IClasseRepository _classes;
    private readonly IMatiereRepository _matieres;
    private readonly IEnseignantRepository _enseignants;
    private readonly ITypeEvaluationRepository _typesEvaluation;
    private readonly IUnitOfWork _uow;
    private readonly IAffectationEnseignantRepository? _affectations;

    public CreerEvaluationHandler(
        IEvaluationRepository evaluations,
        IPeriodeNotationRepository periodes,
        IClasseRepository classes,
        IMatiereRepository matieres,
        IEnseignantRepository enseignants,
        ITypeEvaluationRepository typesEvaluation,
        IUnitOfWork uow,
        IAffectationEnseignantRepository? affectations = null)
    {
        _affectations = affectations;
        _evaluations = evaluations;
        _periodes = periodes;
        _classes = classes;
        _matieres = matieres;
        _enseignants = enseignants;
        _typesEvaluation = typesEvaluation;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerEvaluationCommand request, CancellationToken ct)
    {
        var periode = await _periodes.ObtenirParIdAsync(request.PeriodeId, request.EtablissementId, ct);
        if (periode is null)
            throw new RessourceReferenceeIntrouvableException("période de notation");

        var classe = await _classes.ObtenirParIdAsync(request.ClasseId, request.EtablissementId, ct);
        if (classe is null)
            throw new RessourceReferenceeIntrouvableException("classe");

        var matiere = await _matieres.ObtenirParIdAsync(request.MatiereId, request.EtablissementId, ct);
        if (matiere is null)
            throw new RessourceReferenceeIntrouvableException("matière");
        if (matiere.EstSupprime)
            throw new ErreurValidationException([$"« {matiere.Nom} » a été archivée et ne peut plus recevoir de nouvelle évaluation."]);

        var enseignant = await _enseignants.ObtenirParIdAsync(request.EnseignantId, request.EtablissementId, ct);
        if (enseignant is null)
            throw new RessourceReferenceeIntrouvableException("enseignant");

        // Travail 23 : la période est de l'année de la classe, et la matière y est enseignée.
        var enseignee = _affectations is null
            || (await _affectations.ObtenirToutesAsync(request.EtablissementId, ct)).Any(a => !a.EstSupprime && a.ClasseId == classe.Id && a.MatiereId == matiere.Id && a.AnneeScolaireId == classe.AnneeScolaireId);
        if (CoherenceLiens.Evaluation(classe.AnneeScolaireId, periode.AnneeScolaireId, classe.Nom, enseignee, matiere.Nom) is { } refus)
            throw new ErreurValidationException([refus]);

        var typeEvaluation = await _typesEvaluation.ObtenirParIdAsync(request.TypeEvaluationId, ct);
        if (typeEvaluation is null || (!typeEvaluation.Systeme && typeEvaluation.EtablissementId != request.EtablissementId))
            throw new RessourceReferenceeIntrouvableException("type d'évaluation");

        // Mêmes règles que la modale « Ajouter une évaluation » et que la voie locale (RAPPORT.md §109, D1) : date comprise dans la période, barème et coefficient bornés.
        // Un barème ou un coefficient absent garde sa valeur par défaut (20 et 1), comme avant : seul un nombre fourni est borné.
        ReglesEvaluation.Valider(request.Nom, request.NoteMaximale ?? ReglesNote.BaremeParDefaut, request.Coefficient ?? 1m, request.DateEvaluation, periode.DateDebut, periode.DateFin).LeverSiInvalide();

        var evaluation = new Evaluation(
            request.EtablissementId,
            request.PeriodeId,
            request.ClasseId,
            request.MatiereId,
            request.EnseignantId,
            request.TypeEvaluationId,
            request.Nom,
            request.DateEvaluation,
            request.NoteMaximale,
            request.Coefficient);

        _evaluations.Ajouter(evaluation);
        await _uow.EnregistrerAsync(ct);

        return evaluation.Id;
    }
}
