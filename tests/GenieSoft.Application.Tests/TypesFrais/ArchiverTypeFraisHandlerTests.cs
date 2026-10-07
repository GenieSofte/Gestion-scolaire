using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.TypesFrais.Commands.ArchiverTypeFrais;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.TypesFrais;

public class ArchiverTypeFraisHandlerTests
{
    private static (Mock<ITypeFraisRepository> types, Mock<IDateTimeProvider> horloge, Mock<IUnitOfWork> uow, ArchiverTypeFraisHandler handler) CreerHandler()
    {
        var types = new Mock<ITypeFraisRepository>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(new DateTime(2026, 10, 6, 0, 0, 0, DateTimeKind.Utc));
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverTypeFraisHandler(types.Object, horloge.Object, uow.Object);
        return (types, horloge, uow, handler);
    }

    [Fact]
    public async Task Handle_archive_un_type_de_frais_personnalise_de_letablissement()
    {
        var (types, _, uow, handler) = CreerHandler();
        var etablissementId = Guid.NewGuid();
        var type = new TypeFrais("Cantine", null, false, false, null, false, etablissementId);
        types.Setup(t => t.ObtenirParIdAsync(type.Id, It.IsAny<CancellationToken>())).ReturnsAsync(type);

        await handler.Handle(new ArchiverTypeFraisCommand(etablissementId, type.Id, Guid.NewGuid()), CancellationToken.None);

        Assert.True(type.EstSupprime);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_un_type_systeme()
    {
        var (types, _, uow, handler) = CreerHandler();
        var type = new TypeFrais("Scolarité", null, true, true, null, true, null);
        types.Setup(t => t.ObtenirParIdAsync(type.Id, It.IsAny<CancellationToken>())).ReturnsAsync(type);

        await Assert.ThrowsAsync<ErreurValidationException>(
            () => handler.Handle(new ArchiverTypeFraisCommand(Guid.NewGuid(), type.Id, Guid.NewGuid()), CancellationToken.None));

        Assert.False(type.EstSupprime);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_un_type_dun_autre_etablissement()
    {
        var (types, _, _, handler) = CreerHandler();
        var type = new TypeFrais("Cantine", null, false, false, null, false, Guid.NewGuid());
        types.Setup(t => t.ObtenirParIdAsync(type.Id, It.IsAny<CancellationToken>())).ReturnsAsync(type);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(
            () => handler.Handle(new ArchiverTypeFraisCommand(Guid.NewGuid(), type.Id, Guid.NewGuid()), CancellationToken.None));
    }
}
