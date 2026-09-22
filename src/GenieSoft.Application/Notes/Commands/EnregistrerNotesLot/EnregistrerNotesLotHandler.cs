using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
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
            throw new ErreurValidationException(new[]
            {
                "Impossible d'enregistrer des notes pour une évaluation déjà validée (" +
                string.Join(", ", evaluationsValidees.Select(e => e.Nom)) + ")."
            });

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
            if (notesExistantes.TryGetValue((item.EvaluationId, item.EleveId), out var note))
            {
                var ancienneValeur = note.Valeur;
                note.Modifier(item.Valeur, item.Absent, request.EnregistrePar, maintenant);

                _journalAuditNotes.Ajouter(new JournalAuditNotes(
                    request.EtablissementId, note.Id, "modification", request.EnregistrePar, maintenant,
                    ancienneValeur, item.Valeur, "Saisie en lot"));
            }
            else
            {
                var nouvelleNote = new Note(request.EtablissementId, item.EvaluationId, item.EleveId, item.Valeur, item.Absent, request.EnregistrePar);
                _notes.Ajouter(nouvelleNote);
            }
        }

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
