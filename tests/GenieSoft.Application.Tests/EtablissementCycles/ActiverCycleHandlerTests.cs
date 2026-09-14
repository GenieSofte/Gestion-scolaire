using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.EtablissementCycles.Commands.ActiverCycle;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.EtablissementCycles;

public class ActiverCycleHandlerTests
{
    private static readonly DateTime Maintenant = new(2026, 9, 5, 10, 0, 0, DateTimeKind.Utc);

    private static (ActiverCycleHandler handler, Mock<IEtablissementCycleActifRepository> repo, Mock<IUnitOfWork> uow) CreerHandler(
        EtablissementCycleActif? existant)
    {
        var repo = new Mock<IEtablissementCycleActifRepository>();
        repo.Setup(r => r.ObtenirParCycleAsync(It.IsAny<Guid>(), It.IsAny<Cycle>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existant);

        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(Maintenant);

        var uow = new Mock<IUnitOfWork>();
        var handler = new ActiverCycleHandler(repo.Object, horloge.Object, uow.Object);

        return (handler, repo, uow);
    }

    [Fact]
    public async Task Handle_active_un_cycle_non_encore_actif()
    {
        var (handler, repo, uow) = CreerHandler(existant: null);

        var id = await handler.Handle(new ActiverCycleCommand(Guid.NewGuid(), Cycle.College), CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repo.Verify(r => r.Ajouter(It.IsAny<EtablissementCycleActif>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_CycleDejaActifException_si_le_cycle_est_deja_actif()
    {
        var existant = new EtablissementCycleActif(Guid.NewGuid(), Cycle.College);
        var (handler, repo, _) = CreerHandler(existant);

        await Assert.ThrowsAsync<CycleDejaActifException>(() =>
            handler.Handle(new ActiverCycleCommand(Guid.NewGuid(), Cycle.College), CancellationToken.None));

        repo.Verify(r => r.Ajouter(It.IsAny<EtablissementCycleActif>()), Times.Never);
    }
}
