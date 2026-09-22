using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Matieres.Commands.ArchiverMatiere;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Matieres;

public class ArchiverMatiereHandlerTests
{
    [Fact]
    public async Task Handle_archive_la_matiere_existante()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurId = Guid.NewGuid();
        var matiere = new Matiere(etablissementId, "Mathématiques", "MATH");
        var repo = new Mock<IMatiereRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(matiere.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(matiere);
        var maintenant = DateTime.UtcNow;
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(maintenant);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverMatiereHandler(repo.Object, horloge.Object, uow.Object);

        await handler.Handle(new ArchiverMatiereCommand(etablissementId, matiere.Id, utilisateurId), CancellationToken.None);

        Assert.True(matiere.EstSupprime);
        Assert.Equal(utilisateurId, matiere.SupprimeParId);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_une_exception_si_la_matiere_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<IMatiereRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Matiere?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverMatiereHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ArchiverMatiereCommand(etablissementId, Guid.NewGuid(), null), CancellationToken.None));
    }
}
