using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Evaluations.Commands.CreerEvaluation;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Evaluations;

public class CreerEvaluationHandlerTests
{
    private static (Guid etablissementId, Guid periodeId, Guid classeId, Guid matiereId, Guid enseignantId, Guid typeEvaluationId) NouveauxIdentifiants() =>
        (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    private static (CreerEvaluationHandler handler, Mock<IEvaluationRepository> evaluations) CreerHandler(
        Guid etablissementId, Guid periodeId, Guid classeId, Guid matiereId, Guid enseignantId, Guid typeEvaluationId,
        bool periodeTrouvee = true, bool classeTrouvee = true, bool matiereTrouvee = true, bool enseignantTrouve = true,
        bool typeEvaluationTrouve = true, bool typeEvaluationSysteme = true, Guid? typeEvaluationAutreEtablissement = null)
    {
        var evaluations = new Mock<IEvaluationRepository>();

        var periodes = new Mock<IPeriodeNotationRepository>();
        periodes.Setup(r => r.ObtenirParIdAsync(periodeId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(periodeTrouvee
                ? new PeriodeNotation(etablissementId, Guid.NewGuid(), "1er trimestre", DateTime.UtcNow, DateTime.UtcNow.AddMonths(3))
                : null);

        var classes = new Mock<IClasseRepository>();
        classes.Setup(r => r.ObtenirParIdAsync(classeId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(classeTrouvee
                ? new Classe(etablissementId, "6ème A", Guid.NewGuid(), Guid.NewGuid(), Cycle.College, TypeEnseignement.General)
                : null);

        var matieres = new Mock<IMatiereRepository>();
        matieres.Setup(r => r.ObtenirParIdAsync(matiereId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(matiereTrouvee ? new Matiere(etablissementId, "Mathématiques") : null);

        var enseignants = new Mock<IEnseignantRepository>();
        enseignants.Setup(r => r.ObtenirParIdAsync(enseignantId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enseignantTrouve ? new Enseignant(etablissementId, "Amadou", "Ibrahim", Guid.NewGuid()) : null);

        var typesEvaluation = new Mock<ITypeEvaluationRepository>();
        typesEvaluation.Setup(r => r.ObtenirParIdAsync(typeEvaluationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(typeEvaluationTrouve
                ? new TypeEvaluation("DEVOIR", "Devoir", typeEvaluationSysteme, typeEvaluationSysteme ? null : (typeEvaluationAutreEtablissement ?? etablissementId))
                : null);

        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerEvaluationHandler(evaluations.Object, periodes.Object, classes.Object, matieres.Object, enseignants.Object, typesEvaluation.Object, uow.Object);

        return (handler, evaluations);
    }

    [Fact]
    public async Task Handle_cree_une_evaluation_et_retourne_son_identifiant()
    {
        var (etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId) = NouveauxIdentifiants();
        var (handler, evaluations) = CreerHandler(etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId);

        var id = await handler.Handle(
            new CreerEvaluationCommand(etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId,
                "Devoir n°1", new DateTime(2026, 9, 10, 0, 0, 0, DateTimeKind.Utc), 20, 1),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        evaluations.Verify(r => r.Ajouter(It.IsAny<Evaluation>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_la_periode_nappartient_pas_a_letablissement()
    {
        var (etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId) = NouveauxIdentifiants();
        var (handler, evaluations) = CreerHandler(etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId, periodeTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerEvaluationCommand(etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId,
                "Devoir n°1", new DateTime(2026, 9, 10, 0, 0, 0, DateTimeKind.Utc), null, null),
            CancellationToken.None));

        evaluations.Verify(r => r.Ajouter(It.IsAny<Evaluation>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_la_classe_nappartient_pas_a_letablissement()
    {
        var (etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId) = NouveauxIdentifiants();
        var (handler, evaluations) = CreerHandler(etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId, classeTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerEvaluationCommand(etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId,
                "Devoir n°1", new DateTime(2026, 9, 10, 0, 0, 0, DateTimeKind.Utc), null, null),
            CancellationToken.None));

        evaluations.Verify(r => r.Ajouter(It.IsAny<Evaluation>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_la_matiere_nappartient_pas_a_letablissement()
    {
        var (etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId) = NouveauxIdentifiants();
        var (handler, evaluations) = CreerHandler(etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId, matiereTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerEvaluationCommand(etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId,
                "Devoir n°1", new DateTime(2026, 9, 10, 0, 0, 0, DateTimeKind.Utc), null, null),
            CancellationToken.None));

        evaluations.Verify(r => r.Ajouter(It.IsAny<Evaluation>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_lenseignant_nappartient_pas_a_letablissement()
    {
        var (etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId) = NouveauxIdentifiants();
        var (handler, evaluations) = CreerHandler(etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId, enseignantTrouve: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerEvaluationCommand(etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId,
                "Devoir n°1", new DateTime(2026, 9, 10, 0, 0, 0, DateTimeKind.Utc), null, null),
            CancellationToken.None));

        evaluations.Verify(r => r.Ajouter(It.IsAny<Evaluation>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_type_devaluation_appartient_a_un_autre_etablissement()
    {
        var (etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId) = NouveauxIdentifiants();
        var (handler, evaluations) = CreerHandler(
            etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId,
            typeEvaluationSysteme: false, typeEvaluationAutreEtablissement: Guid.NewGuid());

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerEvaluationCommand(etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId,
                "Devoir n°1", new DateTime(2026, 9, 10, 0, 0, 0, DateTimeKind.Utc), null, null),
            CancellationToken.None));

        evaluations.Verify(r => r.Ajouter(It.IsAny<Evaluation>()), Times.Never);
    }
}
