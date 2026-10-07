using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.PeriodesFrais.Commands.CreerPeriodeFrais;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.PeriodesFrais;

public class CreerPeriodeFraisHandlerTests
{
    [Fact]
    public async Task Handle_cree_et_persiste_une_periode_frais()
    {
        var repoMock = new Mock<IPeriodeFraisRepository>();
        repoMock.Setup(r => r.ObtenirTousAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new CreerPeriodeFraisHandler(repoMock.Object, uowMock.Object);
        var commande = new CreerPeriodeFraisCommand("TRIM1", "Trimestre 1", false, Guid.NewGuid());

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repoMock.Verify(r => r.Ajouter(It.Is<Domain.Entities.PeriodeFrais>(p => p.Code == "TRIM1" && p.Id == id)), Times.Once);
        uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Audit équipe pluridisciplinaire dédié à "Assigner des frais" (RAPPORT.md) : même
    /// correctif que CreerTypeFraisHandler.</summary>
    [Fact]
    public async Task Handle_refuse_un_libelle_deja_utilise_insensible_a_la_casse_et_aux_espaces()
    {
        var etablissementId = Guid.NewGuid();
        var existante = new PeriodeFrais("TRIM1", "Trimestre 1", false, etablissementId);
        var repoMock = new Mock<IPeriodeFraisRepository>();
        repoMock.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync([existante]);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new CreerPeriodeFraisHandler(repoMock.Object, uowMock.Object);
        var commande = new CreerPeriodeFraisCommand("AUTRE", "  trimestre   1  ", false, etablissementId);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
        repoMock.Verify(r => r.Ajouter(It.IsAny<PeriodeFrais>()), Times.Never);
    }
}
