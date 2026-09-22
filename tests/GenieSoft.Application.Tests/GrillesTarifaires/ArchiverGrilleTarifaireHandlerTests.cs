using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.GrillesTarifaires.Commands.ArchiverGrilleTarifaire;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.GrillesTarifaires;

public class ArchiverGrilleTarifaireHandlerTests
{
    [Fact]
    public async Task Handle_archive_la_grille_tarifaire_existante()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurId = Guid.NewGuid();
        var grille = new GrilleTarifaire(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Secteur.Prive, TypeEnseignement.General, 25000m);
        var repo = new Mock<IGrilleTarifaireRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(grille.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(grille);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverGrilleTarifaireHandler(repo.Object, horloge.Object, uow.Object);

        await handler.Handle(new ArchiverGrilleTarifaireCommand(etablissementId, grille.Id, utilisateurId), CancellationToken.None);

        Assert.True(grille.EstSupprime);
        Assert.Equal(utilisateurId, grille.SupprimeParId);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_une_exception_si_la_grille_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<IGrilleTarifaireRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((GrilleTarifaire?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverGrilleTarifaireHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ArchiverGrilleTarifaireCommand(etablissementId, Guid.NewGuid(), null), CancellationToken.None));
    }
}
