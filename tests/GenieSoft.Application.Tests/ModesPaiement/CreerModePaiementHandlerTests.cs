using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.ModesPaiement.Commands.CreerModePaiement;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.ModesPaiement;

public class CreerModePaiementHandlerTests
{
    private static (Mock<IModePaiementRepository> repo, Mock<IUnitOfWork> uow, CreerModePaiementHandler handler) CreerHandler(IReadOnlyList<ModePaiement>? existants = null)
    {
        var repo = new Mock<IModePaiementRepository>();
        repo.Setup(r => r.ObtenirTousAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>())).ReturnsAsync(existants ?? []);
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerModePaiementHandler(repo.Object, uow.Object);
        return (repo, uow, handler);
    }

    [Fact]
    public async Task Handle_cree_et_persiste_un_mode_paiement()
    {
        var (repoMock, uowMock, handler) = CreerHandler();
        var commande = new CreerModePaiementCommand("ESPECES", "Espèces", false, Guid.NewGuid());

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repoMock.Verify(r => r.Ajouter(It.Is<ModePaiement>(m => m.Code == "ESPECES" && m.Id == id)), Times.Once);
        uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Audit équipe pluridisciplinaire dédié à "Enregistrer un paiement" (RAPPORT.md) :
    /// jusqu'ici aucune vérification d'unicité n'existait (Validator, Handler, entité Domain,
    /// index base), ce qui permettait d'accumuler des doublons.</summary>
    [Fact]
    public async Task Handle_refuse_un_libelle_deja_utilise_insensible_a_la_casse_et_aux_espaces()
    {
        var etablissementId = Guid.NewGuid();
        var existant = new ModePaiement("MOBILE_MONEY", "Mobile Money", false, etablissementId);
        var (_, _, handler) = CreerHandler([existant]);
        var commande = new CreerModePaiementCommand("MM", "  mobile   money  ", false, etablissementId);

        var ex = await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
        Assert.Contains("mobile   money", ex.Erreurs.Single(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Handle_accepte_un_libelle_deja_utilise_par_un_mode_archive()
    {
        var etablissementId = Guid.NewGuid();
        var archive = new ModePaiement("ESPECES", "Espèces", false, etablissementId);
        archive.MarquerSupprime(null, DateTime.UtcNow);
        var (_, _, handler) = CreerHandler([archive]);
        var commande = new CreerModePaiementCommand("ESPECES", "Espèces", false, etablissementId);

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
    }
}
