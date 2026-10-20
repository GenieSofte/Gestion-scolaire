using GenieSoft.Application.Bulletins.Queries.ObtenirBulletins;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Bulletins;

public class ObtenirBulletinsHandlerTests
{
    [Fact]
    public async Task Handle_joint_les_lignes_et_la_synthese_a_chaque_bulletin()
    {
        var etablissementId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var gabaritBulletinId = Guid.NewGuid();
        var bulletin = new Bulletin(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), classeId, 1, StatutBulletin.Publie, null, gabaritBulletinId);
        var ligne = new LigneBulletin(etablissementId, bulletin.Id, Guid.NewGuid(), "Mathématiques", 2m, "Amadou Ibrahim", 15m, 12m, 1);
        var synthese = new SyntheseBulletin(etablissementId, bulletin.Id, 14m, 11m, 2, 20);

        var bulletins = new Mock<IBulletinRepository>();
        var lignesBulletin = new Mock<ILigneBulletinRepository>();
        var synthesesBulletin = new Mock<ISyntheseBulletinRepository>();
        bulletins.Setup(b => b.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Bulletin> { bulletin });
        lignesBulletin.Setup(l => l.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<LigneBulletin> { ligne });
        synthesesBulletin.Setup(s => s.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<SyntheseBulletin> { synthese });

        var handler = new ObtenirBulletinsHandler(bulletins.Object, lignesBulletin.Object, synthesesBulletin.Object);
        var resultat = await handler.Handle(new ObtenirBulletinsQuery(etablissementId, classeId, null, null), CancellationToken.None);

        var dto = resultat.Single();
        Assert.Single(dto.Lignes);
        Assert.Equal("Mathématiques", dto.Lignes.Single().NomMatiere);
        Assert.NotNull(dto.Synthese);
        Assert.Equal(14m, dto.Synthese!.MoyenneGenerale);
        // GabaritBulletinId (Point 2 de l'audit) : doit atteindre le DTO exposé au Client, qui en
        // a besoin pour résoudre quel gabarit appliquer au rendu.
        Assert.Equal(gabaritBulletinId, dto.GabaritBulletinId);
    }

    [Fact]
    public async Task Handle_filtre_par_eleve_id()
    {
        var etablissementId = Guid.NewGuid();
        var eleveCible = Guid.NewGuid();
        var bulletinCible = new Bulletin(etablissementId, Guid.NewGuid(), Guid.NewGuid(), eleveCible, Guid.NewGuid(), 1, StatutBulletin.Publie, null);
        var autreBulletin = new Bulletin(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, StatutBulletin.Publie, null);

        var bulletins = new Mock<IBulletinRepository>();
        var lignesBulletin = new Mock<ILigneBulletinRepository>();
        var synthesesBulletin = new Mock<ISyntheseBulletinRepository>();
        bulletins.Setup(b => b.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Bulletin> { bulletinCible, autreBulletin });
        lignesBulletin.Setup(l => l.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<LigneBulletin>());
        synthesesBulletin.Setup(s => s.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<SyntheseBulletin>());

        var handler = new ObtenirBulletinsHandler(bulletins.Object, lignesBulletin.Object, synthesesBulletin.Object);
        var resultat = await handler.Handle(new ObtenirBulletinsQuery(etablissementId, null, null, eleveCible), CancellationToken.None);

        Assert.Single(resultat, b => b.EleveId == eleveCible);
    }
}
