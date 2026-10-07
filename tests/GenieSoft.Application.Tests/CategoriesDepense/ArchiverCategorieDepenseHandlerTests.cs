using GenieSoft.Application.CategoriesDepense.Commands.ArchiverCategorieDepense;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.CategoriesDepense;

public class ArchiverCategorieDepenseHandlerTests
{
    private static (Mock<ICategorieDepenseRepository> categories, Mock<IUnitOfWork> uow, ArchiverCategorieDepenseHandler handler) CreerHandler()
    {
        var categories = new Mock<ICategorieDepenseRepository>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(new DateTime(2026, 10, 7, 0, 0, 0, DateTimeKind.Utc));
        var uow = new Mock<IUnitOfWork>();
        var handler = new ArchiverCategorieDepenseHandler(categories.Object, horloge.Object, uow.Object);
        return (categories, uow, handler);
    }

    [Fact]
    public async Task Handle_archive_une_categorie_personnalisee_de_letablissement()
    {
        var (categories, uow, handler) = CreerHandler();
        var etablissementId = Guid.NewGuid();
        var categorie = new CategorieDepense("Travaux", false, etablissementId);
        categories.Setup(c => c.ObtenirParIdAsync(categorie.Id, It.IsAny<CancellationToken>())).ReturnsAsync(categorie);

        await handler.Handle(new ArchiverCategorieDepenseCommand(etablissementId, categorie.Id, Guid.NewGuid()), CancellationToken.None);

        Assert.True(categorie.EstSupprime);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_une_categorie_systeme()
    {
        var (categories, uow, handler) = CreerHandler();
        var categorie = new CategorieDepense("Eau", true, null);
        categories.Setup(c => c.ObtenirParIdAsync(categorie.Id, It.IsAny<CancellationToken>())).ReturnsAsync(categorie);

        await Assert.ThrowsAsync<ErreurValidationException>(
            () => handler.Handle(new ArchiverCategorieDepenseCommand(Guid.NewGuid(), categorie.Id, Guid.NewGuid()), CancellationToken.None));

        Assert.False(categorie.EstSupprime);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_une_categorie_dun_autre_etablissement()
    {
        var (categories, _, handler) = CreerHandler();
        var categorie = new CategorieDepense("Fournitures", false, Guid.NewGuid());
        categories.Setup(c => c.ObtenirParIdAsync(categorie.Id, It.IsAny<CancellationToken>())).ReturnsAsync(categorie);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(
            () => handler.Handle(new ArchiverCategorieDepenseCommand(Guid.NewGuid(), categorie.Id, Guid.NewGuid()), CancellationToken.None));
    }
}
