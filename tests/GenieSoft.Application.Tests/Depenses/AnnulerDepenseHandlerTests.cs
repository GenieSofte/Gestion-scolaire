using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Depenses.Commands.AnnulerDepense;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Depenses;

public class AnnulerDepenseHandlerTests
{
    private static (Mock<IDepenseRepository> depenses, Mock<IJournalAuditRepository> journal, Mock<IUnitOfWork> uow, AnnulerDepenseHandler handler) CreerHandler()
    {
        var depenses = new Mock<IDepenseRepository>();
        var journal = new Mock<IJournalAuditRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new AnnulerDepenseHandler(depenses.Object, journal.Object, uow.Object);
        return (depenses, journal, uow, handler);
    }

    private static Depense CreerDepense(Guid etablissementId) =>
        new(etablissementId, Guid.NewGuid(), Guid.NewGuid(), 5000m, DateTime.UtcNow, "SONABEL", null, null, null, null);

    [Fact]
    public async Task Handle_annule_une_depense_avec_motif()
    {
        var (depenses, _, uow, handler) = CreerHandler();
        var etablissementId = Guid.NewGuid();
        var depense = CreerDepense(etablissementId);
        depenses.Setup(d => d.ObtenirParIdAsync(depense.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(depense);

        await handler.Handle(new AnnulerDepenseCommand(etablissementId, depense.Id, "Saisie en double", Guid.NewGuid()), CancellationToken.None);

        Assert.True(depense.Annulee);
        Assert.Equal("Saisie en double", depense.MotifAnnulation);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_une_depense_deja_annulee()
    {
        var (depenses, _, uow, handler) = CreerHandler();
        var etablissementId = Guid.NewGuid();
        var depense = CreerDepense(etablissementId);
        depense.Annuler("Premier motif", DateTime.UtcNow);
        depenses.Setup(d => d.ObtenirParIdAsync(depense.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(depense);

        await Assert.ThrowsAsync<DomainException>(
            () => handler.Handle(new AnnulerDepenseCommand(etablissementId, depense.Id, "Nouveau motif", Guid.NewGuid()), CancellationToken.None));

        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_une_depense_introuvable()
    {
        var (depenses, _, _, handler) = CreerHandler();
        depenses.Setup(d => d.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Depense?)null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(
            () => handler.Handle(new AnnulerDepenseCommand(Guid.NewGuid(), Guid.NewGuid(), "Motif", Guid.NewGuid()), CancellationToken.None));
    }
}
