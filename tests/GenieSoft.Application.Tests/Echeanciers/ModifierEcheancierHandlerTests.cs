using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Echeanciers.Commands.ModifierEcheancier;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Echeanciers;

/// <summary>Couvre ModifierEcheancierHandler (2026-10-12) — corrige le bug réel où la seule façon
/// de corriger un échéancier mal saisi était d'en créer un second, dépassant silencieusement le
/// tarif de la grille pour cette période (désormais refusé, voir CreerEcheancierHandlerTests).</summary>
public class ModifierEcheancierHandlerTests
{
    [Fact]
    public async Task Handle_modifie_le_montant_et_recalcule_le_solde_dun_echeancier_jamais_paye()
    {
        var etablissementId = Guid.NewGuid();
        var echeancier = new Echeancier(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null);
        var repo = new Mock<IEcheancierRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(echeancier.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(echeancier);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierEcheancierHandler(repo.Object, horloge.Object, uow.Object);

        await handler.Handle(new ModifierEcheancierCommand(etablissementId, echeancier.Id, 60000m, null), CancellationToken.None);

        Assert.Equal(60000m, echeancier.MontantTotal);
        Assert.Equal(60000m, echeancier.Solde);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_lecheancier_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<IEcheancierRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Echeancier?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierEcheancierHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new ModifierEcheancierCommand(etablissementId, Guid.NewGuid(), 60000m, null), CancellationToken.None));
    }

    /// <summary>"Même un seul paiement, même partiel" (demande explicite de l'utilisateur) : la
    /// garde vit dans Echeancier.Modifier (Domain), ce test prouve seulement qu'elle remonte bien
    /// jusqu'au handler sans être avalée.</summary>
    [Fact]
    public async Task Handle_refuse_si_lecheancier_a_deja_recu_un_paiement_meme_partiel()
    {
        var etablissementId = Guid.NewGuid();
        var echeancier = new Echeancier(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null);
        echeancier.AppliquerPaiement(1000m, DateTime.UtcNow);
        var repo = new Mock<IEcheancierRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(echeancier.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(echeancier);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierEcheancierHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new ModifierEcheancierCommand(etablissementId, echeancier.Id, 60000m, null), CancellationToken.None));
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
