using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.TypesFrais.Commands.CreerTypeFrais;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.TypesFrais;

public class CreerTypeFraisHandlerTests
{
    [Fact]
    public async Task Handle_cree_et_persiste_un_type_frais()
    {
        var repoMock = new Mock<ITypeFraisRepository>();
        repoMock.Setup(r => r.ObtenirTousAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new CreerTypeFraisHandler(repoMock.Object, uowMock.Object);
        var commande = new CreerTypeFraisCommand("Frais de scolarité", "SCOLARITE", true, true, 50000m, false, Guid.NewGuid());

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repoMock.Verify(r => r.Ajouter(It.Is<Domain.Entities.TypeFrais>(t => t.Nom == "Frais de scolarité" && t.Id == id)), Times.Once);
        uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Audit équipe pluridisciplinaire dédié à "Assigner des frais" (RAPPORT.md) :
    /// aucune vérification d'unicité n'existait auparavant, permettant d'accumuler des doublons
    /// visibles dans les sélecteurs de la modale.</summary>
    [Fact]
    public async Task Handle_refuse_un_nom_deja_utilise_insensible_a_la_casse_et_aux_espaces()
    {
        var etablissementId = Guid.NewGuid();
        var existant = new TypeFrais("Trimestre 1", null, true, true, null, false, etablissementId);
        var repoMock = new Mock<ITypeFraisRepository>();
        repoMock.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync([existant]);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new CreerTypeFraisHandler(repoMock.Object, uowMock.Object);
        var commande = new CreerTypeFraisCommand("  trimestre   1  ", null, true, true, null, false, etablissementId);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
        repoMock.Verify(r => r.Ajouter(It.IsAny<TypeFrais>()), Times.Never);
    }

    [Fact]
    public async Task Handle_autorise_un_nom_deja_utilise_par_un_type_archive()
    {
        var etablissementId = Guid.NewGuid();
        var archive = new TypeFrais("Trimestre 1", null, true, true, null, false, etablissementId);
        archive.MarquerSupprime(null, DateTime.UtcNow);
        var repoMock = new Mock<ITypeFraisRepository>();
        repoMock.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync([archive]);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new CreerTypeFraisHandler(repoMock.Object, uowMock.Object);
        var commande = new CreerTypeFraisCommand("Trimestre 1", null, true, true, null, false, etablissementId);

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
    }
}
