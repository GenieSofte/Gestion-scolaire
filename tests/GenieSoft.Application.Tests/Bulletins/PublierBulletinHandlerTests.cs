using GenieSoft.Application.Bulletins.Commands.PublierBulletin;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Bulletins;

public class PublierBulletinHandlerTests
{
    private readonly Guid _etablissementId = Guid.NewGuid();

    private (Mock<IBulletinRepository> bulletins, Mock<ISyntheseBulletinRepository> synthesesBulletin, Mock<IUnitOfWork> uow,
        PublierBulletinHandler handler, Bulletin bulletin) CreerHandler(StatutBulletin statutInitial = StatutBulletin.Genere)
    {
        var bulletins = new Mock<IBulletinRepository>();
        var synthesesBulletin = new Mock<ISyntheseBulletinRepository>();
        var uow = new Mock<IUnitOfWork>();

        var bulletin = new Bulletin(_etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, statutInitial, null);
        bulletins.Setup(b => b.ObtenirParIdAsync(bulletin.Id, _etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(bulletin);

        var handler = new PublierBulletinHandler(bulletins.Object, synthesesBulletin.Object, uow.Object);
        return (bulletins, synthesesBulletin, uow, handler, bulletin);
    }

    [Fact]
    public async Task Handle_publie_le_bulletin_et_renseigne_la_decision()
    {
        var (_, synthesesBulletin, uow, handler, bulletin) = CreerHandler();
        var syntheseBulletin = new SyntheseBulletin(_etablissementId, bulletin.Id, 14m, 12m, 3, 25);
        synthesesBulletin.Setup(s => s.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<SyntheseBulletin> { syntheseBulletin });

        var commande = new PublierBulletinCommand(_etablissementId, bulletin.Id, "Bon trimestre.", "Admis en classe supérieure");
        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(StatutBulletin.Publie, bulletin.Statut);
        Assert.Equal("Bon trimestre.", syntheseBulletin.CommentaireDirection);
        Assert.Equal("Admis en classe supérieure", syntheseBulletin.Decision);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_un_bulletin_deja_publie()
    {
        var (_, synthesesBulletin, _, handler, bulletin) = CreerHandler(StatutBulletin.Publie);
        synthesesBulletin.Setup(s => s.ObtenirTousAsync(_etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<SyntheseBulletin>());

        var commande = new PublierBulletinCommand(_etablissementId, bulletin.Id, null, null);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_bulletin_introuvable()
    {
        var (_, _, _, handler, _) = CreerHandler();
        var commande = new PublierBulletinCommand(_etablissementId, Guid.NewGuid(), null, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
