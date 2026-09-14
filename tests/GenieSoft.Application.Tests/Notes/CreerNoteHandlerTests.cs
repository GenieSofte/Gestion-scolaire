using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Notes.Commands.CreerNote;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Notes;

public class CreerNoteHandlerTests
{
    private static (Guid etablissementId, Guid evaluationId, Guid eleveId) NouveauxIdentifiants() =>
        (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    private static (CreerNoteHandler handler, Mock<INoteRepository> notes) CreerHandler(
        Guid etablissementId, Guid evaluationId, Guid eleveId, bool evaluationTrouvee = true, bool eleveTrouve = true,
        StatutEvaluation statutEvaluation = StatutEvaluation.Brouillon)
    {
        var notes = new Mock<INoteRepository>();

        var evaluations = new Mock<IEvaluationRepository>();
        var evaluation = new Evaluation(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "Devoir n°1", new DateTime(2026, 9, 10, 0, 0, 0, DateTimeKind.Utc));
        if (statutEvaluation == StatutEvaluation.Soumise || statutEvaluation == StatutEvaluation.Validee)
            evaluation.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
        if (statutEvaluation == StatutEvaluation.Validee)
            evaluation.Valider(Guid.NewGuid(), DateTime.UtcNow);

        evaluations.Setup(r => r.ObtenirParIdAsync(evaluationId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(evaluationTrouvee ? evaluation : null);

        var eleves = new Mock<IEleveRepository>();
        eleves.Setup(r => r.ObtenirParIdAsync(eleveId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(eleveTrouve
                ? new Eleve(etablissementId, "MAT-001", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid())
                : null);

        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerNoteHandler(notes.Object, evaluations.Object, eleves.Object, uow.Object);

        return (handler, notes);
    }

    [Fact]
    public async Task Handle_cree_une_note_et_retourne_son_identifiant()
    {
        var (etablissementId, evaluationId, eleveId) = NouveauxIdentifiants();
        var (handler, notes) = CreerHandler(etablissementId, evaluationId, eleveId);
        var creePar = Guid.NewGuid();

        var id = await handler.Handle(
            new CreerNoteCommand(etablissementId, evaluationId, eleveId, 15, false, creePar),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        notes.Verify(r => r.Ajouter(It.IsAny<Note>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_levaluation_nappartient_pas_a_letablissement()
    {
        var (etablissementId, evaluationId, eleveId) = NouveauxIdentifiants();
        var (handler, notes) = CreerHandler(etablissementId, evaluationId, eleveId, evaluationTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerNoteCommand(etablissementId, evaluationId, eleveId, 15, false, Guid.NewGuid()),
            CancellationToken.None));

        notes.Verify(r => r.Ajouter(It.IsAny<Note>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_leleve_nappartient_pas_a_letablissement()
    {
        var (etablissementId, evaluationId, eleveId) = NouveauxIdentifiants();
        var (handler, notes) = CreerHandler(etablissementId, evaluationId, eleveId, eleveTrouve: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerNoteCommand(etablissementId, evaluationId, eleveId, 15, false, Guid.NewGuid()),
            CancellationToken.None));

        notes.Verify(r => r.Ajouter(It.IsAny<Note>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_DomainException_si_levaluation_est_validee()
    {
        var (etablissementId, evaluationId, eleveId) = NouveauxIdentifiants();
        var (handler, notes) = CreerHandler(etablissementId, evaluationId, eleveId, statutEvaluation: StatutEvaluation.Validee);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new CreerNoteCommand(etablissementId, evaluationId, eleveId, 15, false, Guid.NewGuid()),
            CancellationToken.None));

        notes.Verify(r => r.Ajouter(It.IsAny<Note>()), Times.Never);
    }
}
