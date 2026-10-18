using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Notes.Commands.EnregistrerNotesLot;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Notes;

public class EnregistrerNotesLotHandlerTests
{
    private static readonly DateTime Maintenant = new(2026, 9, 5, 10, 0, 0, DateTimeKind.Utc);

    private static Evaluation CreerEvaluationBrouillon(Guid etablissementId) => new(
        etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        "Devoir n°1", new DateTime(2026, 9, 10, 0, 0, 0, DateTimeKind.Utc), 20, 1);

    private static Eleve CreerEleve(Guid etablissementId) =>
        new(etablissementId, Guid.NewGuid().ToString("N")[..8], "Aminata", "Souleymane", new DateTime(2012, 1, 1), Guid.NewGuid());

    [Fact]
    public async Task Handle_cree_les_notes_absentes_et_modifie_celles_qui_existent_deja()
    {
        var etablissementId = Guid.NewGuid();
        var evaluation = CreerEvaluationBrouillon(etablissementId);
        var eleve1 = CreerEleve(etablissementId);
        var eleve2 = CreerEleve(etablissementId);
        var noteExistante = new Note(etablissementId, evaluation.Id, eleve1.Id, valeur: 10, creePar: Guid.NewGuid());

        var evaluations = new Mock<IEvaluationRepository>();
        evaluations.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Evaluation> { evaluation });

        var eleves = new Mock<IEleveRepository>();
        eleves.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Eleve> { eleve1, eleve2 });

        var notes = new Mock<INoteRepository>();
        notes.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Note> { noteExistante });
        Note? noteAjoutee = null;
        notes.Setup(r => r.Ajouter(It.IsAny<Note>())).Callback<Note>(n => noteAjoutee = n);

        var journal = new Mock<IJournalAuditNotesRepository>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(Maintenant);
        var uow = new Mock<IUnitOfWork>();
        var handler = new EnregistrerNotesLotHandler(notes.Object, evaluations.Object, eleves.Object, journal.Object, horloge.Object, uow.Object);
        var enregistrePar = Guid.NewGuid();

        var items = new List<NoteLotItem>
        {
            new(evaluation.Id, eleve1.Id, 15m, false), // modifie la note existante (10 -> 15)
            new(evaluation.Id, eleve2.Id, 12m, false), // crée une nouvelle note
        };

        await handler.Handle(new EnregistrerNotesLotCommand(etablissementId, items, enregistrePar), CancellationToken.None);

        Assert.Equal(15m, noteExistante.Valeur);
        journal.Verify(j => j.Ajouter(It.Is<JournalAuditNotes>(e => e.NoteId == noteExistante.Id && e.AncienneValeur == 10m && e.NouvelleValeur == 15m)), Times.Once);
        Assert.NotNull(noteAjoutee);
        Assert.Equal(eleve2.Id, noteAjoutee!.EleveId);
        Assert.Equal(12m, noteAjoutee.Valeur);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_le_lot_si_une_evaluation_ciblee_est_deja_validee()
    {
        var etablissementId = Guid.NewGuid();
        var evaluation = CreerEvaluationBrouillon(etablissementId);
        evaluation.Soumettre(Guid.NewGuid(), Maintenant);
        evaluation.Valider(Guid.NewGuid(), Maintenant);
        var eleve = CreerEleve(etablissementId);

        var evaluations = new Mock<IEvaluationRepository>();
        evaluations.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Evaluation> { evaluation });
        var eleves = new Mock<IEleveRepository>();
        eleves.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Eleve> { eleve });
        var notes = new Mock<INoteRepository>();
        notes.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Note>());
        var journal = new Mock<IJournalAuditNotesRepository>();
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new EnregistrerNotesLotHandler(notes.Object, evaluations.Object, eleves.Object, journal.Object, horloge.Object, uow.Object);

        var items = new List<NoteLotItem> { new(evaluation.Id, eleve.Id, 15m, false) };

        await Assert.ThrowsAsync<ErreurValidationException>(() =>
            handler.Handle(new EnregistrerNotesLotCommand(etablissementId, items, Guid.NewGuid()), CancellationToken.None));

        notes.Verify(r => r.Ajouter(It.IsAny<Note>()), Times.Never);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_une_evaluation_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var evaluations = new Mock<IEvaluationRepository>();
        evaluations.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Evaluation>());
        var eleves = new Mock<IEleveRepository>();
        var notes = new Mock<INoteRepository>();
        var journal = new Mock<IJournalAuditNotesRepository>();
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new EnregistrerNotesLotHandler(notes.Object, evaluations.Object, eleves.Object, journal.Object, horloge.Object, uow.Object);

        var items = new List<NoteLotItem> { new(Guid.NewGuid(), Guid.NewGuid(), 15m, false) };

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new EnregistrerNotesLotCommand(etablissementId, items, Guid.NewGuid()), CancellationToken.None));
    }

    private static (EnregistrerNotesLotHandler Handler, Mock<INoteRepository> Notes, Mock<IJournalAuditNotesRepository> Journal, Mock<IUnitOfWork> Uow)
        CreerHandler(Guid etablissementId, Evaluation evaluation, IReadOnlyList<Eleve> eleves, IReadOnlyList<Note> notesExistantes)
    {
        var evaluations = new Mock<IEvaluationRepository>();
        evaluations.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Evaluation> { evaluation });
        var elevesRepo = new Mock<IEleveRepository>();
        elevesRepo.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(eleves.ToList());
        var notes = new Mock<INoteRepository>();
        notes.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(notesExistantes.ToList());
        var journal = new Mock<IJournalAuditNotesRepository>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(Maintenant);
        var uow = new Mock<IUnitOfWork>();
        return (new EnregistrerNotesLotHandler(notes.Object, evaluations.Object, elevesRepo.Object, journal.Object, horloge.Object, uow.Object), notes, journal, uow);
    }

    [Fact]
    public async Task Handle_refuse_une_note_superieure_au_bareme_de_l_evaluation()
    {
        var etablissementId = Guid.NewGuid();
        var evaluation = CreerEvaluationBrouillon(etablissementId); // barème 20
        var eleve = CreerEleve(etablissementId);
        var (handler, notes, _, uow) = CreerHandler(etablissementId, evaluation, [eleve], []);

        var ex = await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(
            new EnregistrerNotesLotCommand(etablissementId, [new NoteLotItem(evaluation.Id, eleve.Id, 150m, false)], Guid.NewGuid()), CancellationToken.None));

        Assert.Contains("La note doit être comprise entre 0 et 20.", ex.Erreurs);
        notes.Verify(r => r.Ajouter(It.IsAny<Note>()), Times.Never);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_un_eleve_absent_avec_une_valeur()
    {
        var etablissementId = Guid.NewGuid();
        var evaluation = CreerEvaluationBrouillon(etablissementId);
        var eleve = CreerEleve(etablissementId);
        var (handler, _, _, uow) = CreerHandler(etablissementId, evaluation, [eleve], []);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(
            new EnregistrerNotesLotCommand(etablissementId, [new NoteLotItem(evaluation.Id, eleve.Id, 15m, true)], Guid.NewGuid()), CancellationToken.None));

        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ne_cree_pas_de_ligne_pour_une_cellule_vide_et_ne_touche_pas_une_note_inchangee()
    {
        var etablissementId = Guid.NewGuid();
        var evaluation = CreerEvaluationBrouillon(etablissementId);
        var eleveVide = CreerEleve(etablissementId);
        var eleveInchange = CreerEleve(etablissementId);
        var noteInchangee = new Note(etablissementId, evaluation.Id, eleveInchange.Id, valeur: 12m, creePar: Guid.NewGuid());
        var (handler, notes, journal, uow) = CreerHandler(etablissementId, evaluation, [eleveVide, eleveInchange], [noteInchangee]);

        await handler.Handle(new EnregistrerNotesLotCommand(etablissementId,
        [
            new NoteLotItem(evaluation.Id, eleveVide.Id, null, false),      // cellule restée vide
            new NoteLotItem(evaluation.Id, eleveInchange.Id, 12m, false),   // inchangée
        ], Guid.NewGuid()), CancellationToken.None);

        notes.Verify(r => r.Ajouter(It.IsAny<Note>()), Times.Never);
        journal.Verify(j => j.Ajouter(It.IsAny<JournalAuditNotes>()), Times.Never);
        Assert.Null(noteInchangee.DateModification);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_consigne_la_creation_l_absence_et_le_retrait_avec_leur_action()
    {
        var etablissementId = Guid.NewGuid();
        var evaluation = CreerEvaluationBrouillon(etablissementId);
        var eleveNouveau = CreerEleve(etablissementId);
        var eleveAbsent = CreerEleve(etablissementId);
        var eleveRetire = CreerEleve(etablissementId);
        var noteRetiree = new Note(etablissementId, evaluation.Id, eleveRetire.Id, valeur: 9m, creePar: Guid.NewGuid());
        var (handler, notes, journal, _) = CreerHandler(etablissementId, evaluation, [eleveNouveau, eleveAbsent, eleveRetire], [noteRetiree]);

        await handler.Handle(new EnregistrerNotesLotCommand(etablissementId,
        [
            new NoteLotItem(evaluation.Id, eleveNouveau.Id, 14m, false),
            new NoteLotItem(evaluation.Id, eleveAbsent.Id, null, true),
            new NoteLotItem(evaluation.Id, eleveRetire.Id, null, false),
        ], Guid.NewGuid()), CancellationToken.None);

        notes.Verify(r => r.Ajouter(It.IsAny<Note>()), Times.Exactly(2));
        journal.Verify(j => j.Ajouter(It.Is<JournalAuditNotes>(e => e.Action == "creation" && e.NouvelleValeur == 14m)), Times.Once);
        journal.Verify(j => j.Ajouter(It.Is<JournalAuditNotes>(e => e.Action == "absence")), Times.Once);
        journal.Verify(j => j.Ajouter(It.Is<JournalAuditNotes>(e => e.Action == "retrait" && e.AncienneValeur == 9m && e.NouvelleValeur == null)), Times.Once);
        Assert.Null(noteRetiree.Valeur);
    }
}
