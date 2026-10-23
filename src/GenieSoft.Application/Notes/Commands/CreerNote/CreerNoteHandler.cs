using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;

namespace GenieSoft.Application.Notes.Commands.CreerNote;

public sealed class CreerNoteHandler : IRequestHandler<CreerNoteCommand, Guid>
{
    private readonly INoteRepository _notes;
    private readonly IEvaluationRepository _evaluations;
    private readonly IEleveRepository _eleves;
    private readonly IUnitOfWork _uow;

    public CreerNoteHandler(INoteRepository notes, IEvaluationRepository evaluations, IEleveRepository eleves, IUnitOfWork uow)
    {
        _notes = notes;
        _evaluations = evaluations;
        _eleves = eleves;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreerNoteCommand request, CancellationToken ct)
    {
        var evaluation = await _evaluations.ObtenirParIdAsync(request.EvaluationId, request.EtablissementId, ct);
        if (evaluation is null)
            throw new RessourceReferenceeIntrouvableException("évaluation");
        if (evaluation.Statut == StatutEvaluation.Validee)
            throw new DomainException("Impossible d'ajouter une note à une évaluation déjà validée.");
        if (ReglesNote.ErreurEvaluationModifiable(evaluation.Statut, evaluation.Nom, evaluation.Annulee) is { } evaluationAnnulee)
            throw new DomainException(evaluationAnnulee);

        ReglesNote.Valider(request.Valeur, request.Absent, evaluation.NoteMaximale).LeverSiInvalide();

        var eleve = await _eleves.ObtenirParIdAsync(request.EleveId, request.EtablissementId, ct);
        if (eleve is null)
            throw new RessourceReferenceeIntrouvableException("élève");

        var note = new Note(request.EtablissementId, request.EvaluationId, request.EleveId, request.Valeur, request.Absent, request.CreePar);

        _notes.Ajouter(note);
        await _uow.EnregistrerAsync(ct);

        return note.Id;
    }
}
