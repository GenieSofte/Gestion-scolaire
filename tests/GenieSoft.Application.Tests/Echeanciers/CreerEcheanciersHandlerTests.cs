using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Echeanciers.Commands.CreerEcheanciers;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Echeanciers;

public class CreerEcheanciersHandlerTests
{
    private static (Mock<IEcheancierRepository> echeanciers, Mock<IEleveRepository> eleves, Mock<ITypeFraisRepository> typesFrais, Mock<IPeriodeFraisRepository> periodesFrais, Mock<IUnitOfWork> uow, CreerEcheanciersHandler handler) CreerHandler()
    {
        var echeanciers = new Mock<IEcheancierRepository>();
        var eleves = new Mock<IEleveRepository>();
        var typesFrais = new Mock<ITypeFraisRepository>();
        var periodesFrais = new Mock<IPeriodeFraisRepository>();
        var uow = new Mock<IUnitOfWork>();
        echeanciers.Setup(r => r.ObtenirTousAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        // Année active (§153) : même Id que celle des échéanciers existants des tests de doublon.
        var annee = new AnneeScolaire(Guid.NewGuid(), "2026-2027", DateTime.UtcNow.AddMonths(-2), DateTime.UtcNow.AddMonths(8));
        typeof(GenieSoft.Domain.Common.EntiteBase).GetProperty("Id")!.SetValue(annee, Guid.Parse("20262027-0000-0000-0000-000000000001"));
        var annees = new Mock<IAnneeScolaireRepository>();
        annees.Setup(r => r.ObtenirToutesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync([annee]);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var handler = new CreerEcheanciersHandler(echeanciers.Object, eleves.Object, typesFrais.Object, periodesFrais.Object, uow.Object, annees.Object, horloge.Object);
        return (echeanciers, eleves, typesFrais, periodesFrais, uow, handler);
    }

    [Fact]
    public async Task Handle_cree_un_echeancier_par_periode_selectionnee()
    {
        var (echeanciers, eleves, typesFrais, periodesFrais, uow, handler) = CreerHandler();
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var typeFraisId = Guid.NewGuid();
        var periode1 = Guid.NewGuid();
        var periode2 = Guid.NewGuid();
        var periode3 = Guid.NewGuid();

        eleves.Setup(e => e.ObtenirParIdAsync(eleveId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Eleve(etablissementId, "MAT-001", "Amina", "Souley", new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid()));
        typesFrais.Setup(t => t.ObtenirParIdAsync(typeFraisId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TypeFrais("Scolarité", null, true, true, null, true, null));
        periodesFrais.Setup(p => p.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PeriodeFrais("TRIMESTRE", "Trimestre", true, null));

        var commande = new CreerEcheanciersCommand(
            etablissementId, eleveId, typeFraisId, 25000m,
            [new EcheancePeriodeItem(periode1, new DateTime(2026, 10, 15)), new EcheancePeriodeItem(periode2, new DateTime(2027, 1, 15)), new EcheancePeriodeItem(periode3, new DateTime(2027, 4, 15))]);

        var ids = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(3, ids.Count);
        echeanciers.Verify(r => r.Ajouter(It.Is<Echeancier>(e => e.MontantTotal == 25000m)), Times.Exactly(3));
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_eleve_introuvable()
    {
        var (_, eleves, _, _, uow, handler) = CreerHandler();
        eleves.Setup(e => e.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Eleve?)null);

        var commande = new CreerEcheanciersCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1000m, [new EcheancePeriodeItem(Guid.NewGuid(), null)]);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_un_type_de_frais_archive()
    {
        var (_, eleves, typesFrais, _, _, handler) = CreerHandler();
        var etablissementId = Guid.NewGuid();
        eleves.Setup(e => e.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Eleve(etablissementId, "MAT-003", "Halima", "Issoufou", new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid()));
        var typeFraisArchive = new TypeFrais("Cantine", null, false, false, null, false, etablissementId);
        typeFraisArchive.MarquerSupprime(null, DateTime.UtcNow);
        typesFrais.Setup(t => t.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(typeFraisArchive);

        var commande = new CreerEcheanciersCommand(etablissementId, Guid.NewGuid(), Guid.NewGuid(), 1000m, [new EcheancePeriodeItem(Guid.NewGuid(), null)]);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
    }

    /// <summary>Point 13.1 — même garde que CreerEcheancierHandler, appliquée une fois par
    /// période : une seule période déjà assignée doit annuler TOUT le lot (tout ou rien),
    /// jamais créer seulement les périodes valides.</summary>
    [Fact]
    public async Task Handle_annule_tout_le_lot_si_une_seule_periode_est_deja_assignee()
    {
        var (echeanciers, eleves, typesFrais, periodesFrais, uow, handler) = CreerHandler();
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var typeFraisId = Guid.NewGuid();
        var periodeLibre = Guid.NewGuid();
        var periodeDejaAssignee = Guid.NewGuid();

        eleves.Setup(e => e.ObtenirParIdAsync(eleveId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Eleve(etablissementId, "MAT-005", "Rabi", "Sani", new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid()));
        typesFrais.Setup(t => t.ObtenirParIdAsync(typeFraisId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TypeFrais("Scolarité", null, true, true, null, true, null));
        periodesFrais.Setup(p => p.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PeriodeFrais("TRIMESTRE", "Trimestre", true, null));

        var existant = new Echeancier(etablissementId, eleveId, typeFraisId, periodeDejaAssignee, Guid.Parse("20262027-0000-0000-0000-000000000001"), 30000m, null);
        echeanciers.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync([existant]);

        var commande = new CreerEcheanciersCommand(
            etablissementId, eleveId, typeFraisId, 20000m,
            [new EcheancePeriodeItem(periodeLibre, null), new EcheancePeriodeItem(periodeDejaAssignee, null)]);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
        echeanciers.Verify(r => r.Ajouter(It.IsAny<Echeancier>()), Times.Never);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_une_meme_periode_selectionnee_deux_fois()
    {
        var (echeanciers, eleves, typesFrais, periodesFrais, _, handler) = CreerHandler();
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var periodeId = Guid.NewGuid();

        eleves.Setup(e => e.ObtenirParIdAsync(eleveId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Eleve(etablissementId, "MAT-006", "Oumar", "Ibrahim", new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid()));
        typesFrais.Setup(t => t.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TypeFrais("Scolarité", null, true, true, null, true, null));

        var commande = new CreerEcheanciersCommand(
            etablissementId, eleveId, Guid.NewGuid(), 20000m,
            [new EcheancePeriodeItem(periodeId, null), new EcheancePeriodeItem(periodeId, null)]);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
        echeanciers.Verify(r => r.Ajouter(It.IsAny<Echeancier>()), Times.Never);
    }
}
