using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;

namespace GenieSoft.Application.Notes.Commands.ModifierNote;

public sealed class ModifierNoteHandler : IRequestHandler<ModifierNoteCommand, Unit>
{
    private readonly INoteRepository _notes;
    private readonly IEvaluationRepository _evaluations;
    private readonly IJournalAuditNotesRepository _journalAuditNotes;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ModifierNoteHandler(
        INoteRepository notes,
        IEvaluationRepository evaluations,
        IJournalAuditNotesRepository journalAuditNotes,
        IDateTimeProvider horloge,
        IUnitOfWork uow)
    {
        _notes = notes;
        _evaluations = evaluations;
        _journalAuditNotes = journalAuditNotes;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(ModifierNoteCommand request, CancellationToken ct)
    {
        var note = await _notes.ObtenirParIdAsync(request.NoteId, request.EtablissementId, ct);
        if (note is null)
            throw new RessourceReferenceeIntrouvableException("note");

        var evaluation = await _evaluations.ObtenirParIdAsync(note.EvaluationId, request.EtablissementId, ct);
        if (evaluation is null)
            throw new RessourceReferenceeIntrouvableException("évaluation");
        if (evaluation.Statut == StatutEvaluation.Validee)
            throw new DomainException("Impossible de modifier une note d'une évaluation déjà validée.");
        if (ReglesNote.ErreurEvaluationModifiable(evaluation.Statut, evaluation.Nom, evaluation.Annulee) is { } evaluationAnnulee)
            throw new DomainException(evaluationAnnulee);

        ReglesNote.Valider(request.NouvelleValeur, request.Absent, evaluation.NoteMaximale).LeverSiInvalide();

        var maintenant = _horloge.Maintenant;
        var ancienneValeur = note.Valeur;

        note.Modifier(request.NouvelleValeur, request.Absent, request.ModifiePar, maintenant);

        var entree = new JournalAuditNotes(
            request.EtablissementId,
            note.Id,
            "modification",
            request.ModifiePar,
            maintenant,
            ancienneValeur,
            request.NouvelleValeur,
            request.Motif);

        _journalAuditNotes.Ajouter(entree);
        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
