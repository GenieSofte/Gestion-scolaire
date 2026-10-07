using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.ModesPaiement.Commands.ArchiverModePaiement;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.ModesPaiement;

public class ArchiverModePaiementHandlerTests
{
    private static (Mock<IModePaiementRepository> modes, Mock<IDateTimeProvider> horloge, Mock<IUnitOfWork> uow, ArchiverModePaiementHandler handler) CreerHandler()
    {
        var modes = new Mock<IModePaiementRepository>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(new DateTime(2026, 10, 7, 0, 0, 0, DateTimeKind.Utc));
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverModePaiementHandler(modes.Object, horloge.Object, uow.Object);
        return (modes, horloge, uow, handler);
    }

    [Fact]
    public async Task Handle_archive_un_mode_de_paiement_personnalise_de_letablissement()
    {
        var (modes, _, uow, handler) = CreerHandler();
        var etablissementId = Guid.NewGuid();
        var mode = new ModePaiement("MOBILE_MONEY", "Mobile Money", false, etablissementId);
        modes.Setup(m => m.ObtenirParIdAsync(mode.Id, It.IsAny<CancellationToken>())).ReturnsAsync(mode);

        await handler.Handle(new ArchiverModePaiementCommand(etablissementId, mode.Id, Guid.NewGuid()), CancellationToken.None);

        Assert.True(mode.EstSupprime);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_un_mode_systeme()
    {
        var (modes, _, uow, handler) = CreerHandler();
        var mode = new ModePaiement("ESPECES", "Espèces", true, null);
        modes.Setup(m => m.ObtenirParIdAsync(mode.Id, It.IsAny<CancellationToken>())).ReturnsAsync(mode);

        await Assert.ThrowsAsync<ErreurValidationException>(
            () => handler.Handle(new ArchiverModePaiementCommand(Guid.NewGuid(), mode.Id, Guid.NewGuid()), CancellationToken.None));

        Assert.False(mode.EstSupprime);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_un_mode_dun_autre_etablissement()
    {
        var (modes, _, _, handler) = CreerHandler();
        var mode = new ModePaiement("CHEQUE", "Chèque", false, Guid.NewGuid());
        modes.Setup(m => m.ObtenirParIdAsync(mode.Id, It.IsAny<CancellationToken>())).ReturnsAsync(mode);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(
            () => handler.Handle(new ArchiverModePaiementCommand(Guid.NewGuid(), mode.Id, Guid.NewGuid()), CancellationToken.None));
    }
}
