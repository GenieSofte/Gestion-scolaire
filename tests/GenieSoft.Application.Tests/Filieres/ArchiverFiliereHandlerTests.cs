using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Filieres.Commands.ArchiverFiliere;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Filieres;

public class ArchiverFiliereHandlerTests
{
    [Fact]
    public async Task Handle_archive_la_filiere_existante()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurId = Guid.NewGuid();
        var filiere = new Filiere(etablissementId, "Série C", Guid.NewGuid());
        var repo = new Mock<IFiliereRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(filiere.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(filiere);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverFiliereHandler(repo.Object, horloge.Object, uow.Object);

        await handler.Handle(new ArchiverFiliereCommand(etablissementId, filiere.Id, utilisateurId), CancellationToken.None);

        Assert.True(filiere.EstSupprime);
        Assert.Equal(utilisateurId, filiere.SupprimeParId);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_une_exception_si_la_filiere_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<IFiliereRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Filiere?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverFiliereHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ArchiverFiliereCommand(etablissementId, Guid.NewGuid(), null), CancellationToken.None));
    }
}
