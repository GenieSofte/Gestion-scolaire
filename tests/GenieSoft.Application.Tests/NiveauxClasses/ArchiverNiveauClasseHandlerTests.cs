using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.NiveauxClasses.Commands.ArchiverNiveauClasse;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.NiveauxClasses;

public class ArchiverNiveauClasseHandlerTests
{
    [Fact]
    public async Task Handle_archive_le_niveau_de_classe_existant()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurId = Guid.NewGuid();
        var niveau = new NiveauClasse(etablissementId, "6ème", Cycle.College);
        var repo = new Mock<INiveauClasseRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(niveau.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(niveau);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverNiveauClasseHandler(repo.Object, horloge.Object, uow.Object);

        await handler.Handle(new ArchiverNiveauClasseCommand(etablissementId, niveau.Id, utilisateurId), CancellationToken.None);

        Assert.True(niveau.EstSupprime);
        Assert.Equal(utilisateurId, niveau.SupprimeParId);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_une_exception_si_le_niveau_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<INiveauClasseRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((NiveauClasse?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverNiveauClasseHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ArchiverNiveauClasseCommand(etablissementId, Guid.NewGuid(), null), CancellationToken.None));
    }
}
