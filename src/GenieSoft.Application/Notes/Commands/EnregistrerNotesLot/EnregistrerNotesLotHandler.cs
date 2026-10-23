using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using MediatR;

namespace GenieSoft.Application.Notes.Commands.EnregistrerNotesLot;

public sealed class EnregistrerNotesLotHandler : IRequestHandler<EnregistrerNotesLotCommand, Unit>
{
    private readonly INoteRepository _notes;
    private readonly IEvaluationRepository _evaluations;
    private readonly IEleveRepository _eleves;
    private readonly IJournalAuditNotesRepository _journalAuditNotes;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public EnregistrerNotesLotHandler(
        INoteRepository notes, IEvaluationRepository evaluations, IEleveRepository eleves,
        IJournalAuditNotesRepository journalAuditNotes, IDateTimeProvider horloge, IUnitOfWork uow)
    {
        _notes = notes;
        _evaluations = evaluations;
        _eleves = eleves;
        _journalAuditNotes = journalAuditNotes;
        _horloge = horloge;
        _uow = uow;
    }

    public async Task<Unit> Handle(EnregistrerNotesLotCommand request, CancellationToken ct)
    {
        var idsEvaluations = request.Notes.Select(n => n.EvaluationId).Distinct().ToList();
        var evaluationsParId = (await _evaluations.ObtenirToutesAsync(request.EtablissementId, ct))
            .Where(e => idsEvaluations.Contains(e.Id))
            .ToDictionary(e => e.Id);

        if (idsEvaluations.Any(id => !evaluationsParId.ContainsKey(id)))
            throw new RessourceReferenceeIntrouvableException("évaluation");

        var evaluationsValidees = evaluationsParId.Values.Where(e => e.Statut == StatutEvaluation.Validee).ToList();
        if (evaluationsValidees.Count > 0)
            throw new ErreurValidationException(evaluationsValidees.Select(e => ReglesNote.MessageEvaluationVerrouillee(e.Nom)).ToList());

        var evaluationsAnnulees = evaluationsParId.Values.Where(e => e.Annulee).ToList();
        if (evaluationsAnnulees.Count > 0)
            throw new ErreurValidationException(evaluationsAnnulees.Select(e => ReglesNote.ErreurEvaluationModifiable(e.Statut, e.Nom, annulee: true)!).ToList());

        // Mêmes règles que la saisie et que la voie locale (RAPPORT.md §109, lot 1D) : note entre 0 et le BARÈME de son évaluation, jamais « absent » avec une valeur.
        var erreurs = request.Notes
            .Select(n => ReglesNote.Valider(n.Valeur, n.Absent, evaluationsParId[n.EvaluationId].NoteMaximale).Erreur(ReglesNote.ChampValeur))
            .Where(e => e is not null)
            .Select(e => e!)
            .Distinct()
            .ToList();
        if (erreurs.Count > 0)
            throw new ErreurValidationException(erreurs);

        var idsEleves = request.Notes.Select(n => n.EleveId).Distinct().ToHashSet();
        var elevesExistants = (await _eleves.ObtenirTousAsync(request.EtablissementId, ct))
            .Select(e => e.Id)
            .ToHashSet();
        if (idsEleves.Any(id => !elevesExistants.Contains(id)))
            throw new RessourceReferenceeIntrouvableException("élève");

        var notesExistantes = (await _notes.ObtenirToutesAsync(request.EtablissementId, ct))
            .Where(n => idsEvaluations.Contains(n.EvaluationId))
            .ToDictionary(n => (n.EvaluationId, n.EleveId));

        var maintenant = _horloge.Maintenant;

        foreach (var item in request.Notes)
        {
            var existe = notesExistantes.TryGetValue((item.EvaluationId, item.EleveId), out var note);

            // Rien n'est écrit, ni dans la note ni dans le journal, quand rien ne change : une cellule restée vide ne crée plus de ligne et une valeur inchangée n'est plus
            // re-datée (donc plus re-poussée à la synchronisation) ni consignée comme « modification » (RAPPORT.md §109, C1).
            var action = ReglesNote.ActionJournal(existe, note?.Valeur, note?.Absent ?? false, item.Valeur, item.Absent);
            if (action is null)
                continue;

            if (existe)
            {
                var ancienneValeur = note!.Valeur;
                note.Modifier(item.Valeur, item.Absent, request.EnregistrePar, maintenant);

                _journalAuditNotes.Ajouter(new JournalAuditNotes(
                    request.EtablissementId, note.Id, action, request.EnregistrePar, maintenant,
                    ancienneValeur, item.Valeur, "Saisie en lot"));
            }
            else
            {
                var nouvelleNote = new Note(request.EtablissementId, item.EvaluationId, item.EleveId, item.Valeur, item.Absent, request.EnregistrePar);
                _notes.Ajouter(nouvelleNote);

                _journalAuditNotes.Ajouter(new JournalAuditNotes(
                    request.EtablissementId, nouvelleNote.Id, action, request.EnregistrePar, maintenant,
                    null, item.Valeur, "Saisie en lot"));
            }
        }

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
