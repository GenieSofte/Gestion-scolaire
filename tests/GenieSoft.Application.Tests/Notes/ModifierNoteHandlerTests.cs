using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Notes.Commands.ModifierNote;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Notes;

public class ModifierNoteHandlerTests
{
    private static readonly DateTime Maintenant = new(2026, 9, 5, 10, 0, 0, DateTimeKind.Utc);

    private static (ModifierNoteHandler handler, Mock<INoteRepository> notes, Mock<IJournalAuditNotesRepository> journal, Mock<IUnitOfWork> uow)
        CreerHandler(
            Guid etablissementId,
            Note? note,
            Guid? noteId = null,
            StatutEvaluation statutEvaluation = StatutEvaluation.Brouillon,
            bool evaluationTrouvee = true)
    {
        var idRecherche = noteId ?? note?.Id ?? Guid.NewGuid();

        var notes = new Mock<INoteRepository>();
        notes.Setup(r => r.ObtenirParIdAsync(idRecherche, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(note);

        var evaluations = new Mock<IEvaluationRepository>();
        if (note is not null)
        {
            var evaluation = new Evaluation(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                "Devoir n°1", new DateTime(2026, 9, 10, 0, 0, 0, DateTimeKind.Utc));
            if (statutEvaluation == StatutEvaluation.Soumise || statutEvaluation == StatutEvaluation.Validee)
                evaluation.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
            if (statutEvaluation == StatutEvaluation.Validee)
                evaluation.Valider(Guid.NewGuid(), DateTime.UtcNow);

            evaluations.Setup(r => r.ObtenirParIdAsync(note.EvaluationId, etablissementId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(evaluationTrouvee ? evaluation : null);
        }

        var journal = new Mock<IJournalAuditNotesRepository>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(Maintenant);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierNoteHandler(notes.Object, evaluations.Object, journal.Object, horloge.Object, uow.Object);

        return (handler, notes, journal, uow);
    }

    [Fact]
    public async Task Handle_modifie_la_note_et_ecrit_une_entree_daudit_avec_lancienne_et_la_nouvelle_valeur()
    {
        var etablissementId = Guid.NewGuid();
        var note = new Note(etablissementId, Guid.NewGuid(), Guid.NewGuid(), valeur: 12, creePar: Guid.NewGuid());
        var (handler, _, journal, uow) = CreerHandler(etablissementId, note);
        var modifiePar = Guid.NewGuid();

        await handler.Handle(
            new ModifierNoteCommand(etablissementId, note.Id, 14, false, "Erreur de saisie", modifiePar),
            CancellationToken.None);

        Assert.Equal(14, note.Valeur);
        Assert.Equal(modifiePar, note.ModifiePar);
        journal.Verify(j => j.Ajouter(It.Is<JournalAuditNotes>(entree =>
            entree.NoteId == note.Id &&
            entree.AncienneValeur == 12 &&
            entree.NouvelleValeur == 14 &&
            entree.Motif == "Erreur de saisie" &&
            entree.EffectuePar == modifiePar)), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_la_note_nappartient_pas_a_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var noteId = Guid.NewGuid();
        var (handler, _, journal, _) = CreerHandler(etablissementId, note: null, noteId: noteId);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new ModifierNoteCommand(etablissementId, noteId, 14, false, "Erreur de saisie", Guid.NewGuid()),
            CancellationToken.None));

        journal.Verify(j => j.Ajouter(It.IsAny<JournalAuditNotes>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_DomainException_si_levaluation_est_validee()
    {
        var etablissementId = Guid.NewGuid();
        var note = new Note(etablissementId, Guid.NewGuid(), Guid.NewGuid(), valeur: 12, creePar: Guid.NewGuid());
        var (handler, _, journal, _) = CreerHandler(etablissementId, note, statutEvaluation: StatutEvaluation.Validee);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new ModifierNoteCommand(etablissementId, note.Id, 14, false, "Erreur de saisie", Guid.NewGuid()),
            CancellationToken.None));

        Assert.Equal(12, note.Valeur);
        journal.Verify(j => j.Ajouter(It.IsAny<JournalAuditNotes>()), Times.Never);
    }
}
