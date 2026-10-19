using GenieSoft.Application.CoefficientsMatiere.Commands.CreerCoefficientMatiere;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.CoefficientsMatiere;

public class CreerCoefficientMatiereHandlerTests
{
    private static (Guid etablissementId, Guid matiereId, Guid niveauClasseId, Guid anneeScolaireId) NouveauxIdentifiants() =>
        (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    private static (CreerCoefficientMatiereHandler handler, Mock<ICoefficientMatiereRepository> coefficients) CreerHandler(
        Guid etablissementId, Guid matiereId, Guid niveauClasseId, Guid anneeScolaireId,
        bool matiereTrouvee = true, bool niveauClasseTrouve = true, bool anneeScolaireTrouvee = true,
        bool matiereArchivee = false)
    {
        var coefficients = new Mock<ICoefficientMatiereRepository>();

        var matieres = new Mock<IMatiereRepository>();
        Matiere? matiere = matiereTrouvee ? new Matiere(etablissementId, "Mathématiques") : null;
        if (matiere is not null && matiereArchivee) matiere.MarquerSupprime(null, DateTime.UtcNow);
        matieres.Setup(r => r.ObtenirParIdAsync(matiereId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(matiere);

        var niveauxClasses = new Mock<INiveauClasseRepository>();
        niveauxClasses.Setup(r => r.ObtenirParIdAsync(niveauClasseId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(niveauClasseTrouve ? new NiveauClasse(etablissementId, "6ème", Cycle.College) : null);

        var anneesScolaires = new Mock<IAnneeScolaireRepository>();
        anneesScolaires.Setup(r => r.ObtenirParIdAsync(anneeScolaireId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(anneeScolaireTrouvee
                ? new AnneeScolaire(etablissementId, "2026-2027", DateTime.UtcNow, DateTime.UtcNow.AddMonths(9))
                : null);

        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerCoefficientMatiereHandler(coefficients.Object, matieres.Object, niveauxClasses.Object, anneesScolaires.Object, uow.Object);

        return (handler, coefficients);
    }

    [Fact]
    public async Task Handle_cree_un_coefficient_matiere_et_retourne_son_identifiant()
    {
        var (etablissementId, matiereId, niveauClasseId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, coefficients) = CreerHandler(etablissementId, matiereId, niveauClasseId, anneeScolaireId);

        var id = await handler.Handle(
            new CreerCoefficientMatiereCommand(etablissementId, matiereId, niveauClasseId, anneeScolaireId, 3),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        coefficients.Verify(r => r.Ajouter(It.IsAny<CoefficientMatiere>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_la_matiere_nappartient_pas_a_letablissement()
    {
        var (etablissementId, matiereId, niveauClasseId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, coefficients) = CreerHandler(etablissementId, matiereId, niveauClasseId, anneeScolaireId, matiereTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerCoefficientMatiereCommand(etablissementId, matiereId, niveauClasseId, anneeScolaireId, 3),
            CancellationToken.None));

        coefficients.Verify(r => r.Ajouter(It.IsAny<CoefficientMatiere>()), Times.Never);
    }

    /// <summary>Point 10.1 de l'audit (2026-10-19).</summary>
    [Fact]
    public async Task Handle_refuse_une_matiere_archivee()
    {
        var (etablissementId, matiereId, niveauClasseId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, coefficients) = CreerHandler(etablissementId, matiereId, niveauClasseId, anneeScolaireId, matiereArchivee: true);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(
            new CreerCoefficientMatiereCommand(etablissementId, matiereId, niveauClasseId, anneeScolaireId, 3),
            CancellationToken.None));

        coefficients.Verify(r => r.Ajouter(It.IsAny<CoefficientMatiere>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_niveau_de_classe_nappartient_pas_a_letablissement()
    {
        var (etablissementId, matiereId, niveauClasseId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, coefficients) = CreerHandler(etablissementId, matiereId, niveauClasseId, anneeScolaireId, niveauClasseTrouve: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerCoefficientMatiereCommand(etablissementId, matiereId, niveauClasseId, anneeScolaireId, 3),
            CancellationToken.None));

        coefficients.Verify(r => r.Ajouter(It.IsAny<CoefficientMatiere>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_lannee_scolaire_nappartient_pas_a_letablissement()
    {
        var (etablissementId, matiereId, niveauClasseId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, coefficients) = CreerHandler(etablissementId, matiereId, niveauClasseId, anneeScolaireId, anneeScolaireTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerCoefficientMatiereCommand(etablissementId, matiereId, niveauClasseId, anneeScolaireId, 3),
            CancellationToken.None));

        coefficients.Verify(r => r.Ajouter(It.IsAny<CoefficientMatiere>()), Times.Never);
    }
}
