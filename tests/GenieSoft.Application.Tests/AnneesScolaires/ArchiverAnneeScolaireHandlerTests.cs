using GenieSoft.Application.AnneesScolaires.Commands.ArchiverAnneeScolaire;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.AnneesScolaires;

public class ArchiverAnneeScolaireHandlerTests
{
    [Fact]
    public async Task Handle_archive_l_annee_scolaire_existante()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurId = Guid.NewGuid();
        var annee = new AnneeScolaire(etablissementId, "2026-2027",
            new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc));
        var repo = new Mock<IAnneeScolaireRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(annee.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(annee);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverAnneeScolaireHandler(repo.Object, horloge.Object, uow.Object);

        await handler.Handle(new ArchiverAnneeScolaireCommand(etablissementId, annee.Id, utilisateurId), CancellationToken.None);

        Assert.True(annee.EstSupprime);
        Assert.Equal(utilisateurId, annee.SupprimeParId);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_une_exception_si_l_annee_scolaire_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<IAnneeScolaireRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((AnneeScolaire?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverAnneeScolaireHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ArchiverAnneeScolaireCommand(etablissementId, Guid.NewGuid(), null), CancellationToken.None));
    }
}
