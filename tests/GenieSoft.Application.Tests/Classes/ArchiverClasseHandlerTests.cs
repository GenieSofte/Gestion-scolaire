using GenieSoft.Application.Classes.Commands.ArchiverClasse;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Classes;

public class ArchiverClasseHandlerTests
{
    [Fact]
    public async Task Handle_archive_la_classe_existante()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurId = Guid.NewGuid();
        var classe = new Classe(etablissementId, "6ème A", Guid.NewGuid(), Guid.NewGuid(), Cycle.College, TypeEnseignement.General);
        var repo = new Mock<IClasseRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(classe.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(classe);
        var maintenant = DateTime.UtcNow;
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(maintenant);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverClasseHandler(repo.Object, horloge.Object, uow.Object);

        await handler.Handle(new ArchiverClasseCommand(etablissementId, classe.Id, utilisateurId), CancellationToken.None);

        Assert.True(classe.EstSupprime);
        Assert.Equal(utilisateurId, classe.SupprimeParId);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_une_exception_si_la_classe_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<IClasseRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Classe?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverClasseHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ArchiverClasseCommand(etablissementId, Guid.NewGuid(), null), CancellationToken.None));
    }
}
