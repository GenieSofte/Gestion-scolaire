using GenieSoft.Application.AffectationsEnseignants.Commands.ArchiverAffectationEnseignant;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.AffectationsEnseignants;

/// <summary>Point 7.3 de l'audit (2026-10-19) — jusqu'ici aucune commande ne permettait
/// de désactiver une affectation existante.</summary>
public class ArchiverAffectationEnseignantHandlerTests
{
    [Fact]
    public async Task Handle_archive_l_affectation_existante()
    {
        var etablissementId = Guid.NewGuid();
        var affectation = new AffectationEnseignant(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var repo = new Mock<IAffectationEnseignantRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(affectation.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(affectation);
        var maintenant = DateTime.UtcNow;
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(maintenant);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverAffectationEnseignantHandler(repo.Object, horloge.Object, uow.Object);

        await handler.Handle(new ArchiverAffectationEnseignantCommand(etablissementId, affectation.Id), CancellationToken.None);

        Assert.True(affectation.EstSupprime);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_une_exception_si_l_affectation_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<IAffectationEnseignantRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((AffectationEnseignant?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverAffectationEnseignantHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ArchiverAffectationEnseignantCommand(etablissementId, Guid.NewGuid()), CancellationToken.None));
    }
}
