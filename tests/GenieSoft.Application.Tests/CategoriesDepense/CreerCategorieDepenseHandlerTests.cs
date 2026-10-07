using GenieSoft.Application.CategoriesDepense.Commands.CreerCategorieDepense;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.CategoriesDepense;

public class CreerCategorieDepenseHandlerTests
{
    private static (Mock<ICategorieDepenseRepository> repo, Mock<IUnitOfWork> uow, CreerCategorieDepenseHandler handler) CreerHandler(IReadOnlyList<CategorieDepense>? existantes = null)
    {
        var repo = new Mock<ICategorieDepenseRepository>();
        repo.Setup(r => r.ObtenirTousAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>())).ReturnsAsync(existantes ?? []);
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerCategorieDepenseHandler(repo.Object, uow.Object);
        return (repo, uow, handler);
    }

    [Fact]
    public async Task Handle_cree_et_persiste_une_categorie()
    {
        var (repoMock, uowMock, handler) = CreerHandler();
        var commande = new CreerCategorieDepenseCommand("Eau", false, Guid.NewGuid());

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repoMock.Verify(r => r.Ajouter(It.Is<CategorieDepense>(c => c.Nom == "Eau" && c.Id == id)), Times.Once);
        uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_un_nom_deja_utilise_insensible_a_la_casse_et_aux_espaces()
    {
        var etablissementId = Guid.NewGuid();
        var existante = new CategorieDepense("Électricité", false, etablissementId);
        var (_, _, handler) = CreerHandler([existante]);
        var commande = new CreerCategorieDepenseCommand("  électricité  ", false, etablissementId);

        var ex = await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
        Assert.Contains("électricité", ex.Erreurs.Single(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Handle_accepte_un_nom_deja_utilise_par_une_categorie_archivee()
    {
        var etablissementId = Guid.NewGuid();
        var archivee = new CategorieDepense("Eau", false, etablissementId);
        archivee.MarquerSupprime(null, DateTime.UtcNow);
        var (_, _, handler) = CreerHandler([archivee]);
        var commande = new CreerCategorieDepenseCommand("Eau", false, etablissementId);

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
    }
}
