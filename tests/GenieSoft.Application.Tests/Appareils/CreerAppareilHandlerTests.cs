using GenieSoft.Application.Appareils.Commands.CreerAppareil;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Appareils;

public class CreerAppareilHandlerTests
{
    [Fact]
    public async Task Handle_cree_et_persiste_un_appareil_avec_l_id_fourni_par_le_client()
    {
        var repoMock = new Mock<IAppareilRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new CreerAppareilHandler(repoMock.Object, uowMock.Object);
        var appareilId = Guid.NewGuid();
        var commande = new CreerAppareilCommand(appareilId, Guid.NewGuid(), "Tablette Direction", "android");

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(appareilId, id);
        repoMock.Verify(r => r.Ajouter(It.Is<Domain.Entities.Appareil>(a => a.NomAppareil == "Tablette Direction" && a.Id == appareilId)), Times.Once);
        uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Le client appelle cet endpoint à chaque cycle de sync, pas seulement à la première
    /// fois (auto-réparation si son état local "déjà enregistré" est perdu) — un second appel avec
    /// le même AppareilId ne doit ni échouer ni dupliquer la ligne côté serveur.</summary>
    [Fact]
    public async Task Handle_est_idempotent_si_l_appareil_existe_deja()
    {
        var appareilId = Guid.NewGuid();
        var etablissementId = Guid.NewGuid();
        var appareilExistant = new Domain.Entities.Appareil(appareilId, etablissementId, "Tablette Direction", "android");
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(appareilId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appareilExistant);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new CreerAppareilHandler(repoMock.Object, uowMock.Object);
        var commande = new CreerAppareilCommand(appareilId, etablissementId, "Tablette Direction", "android");

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(appareilId, id);
        repoMock.Verify(r => r.Ajouter(It.IsAny<Domain.Entities.Appareil>()), Times.Never);
        uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_enregistre_lempreinte_sur_un_nouvel_appareil()
    {
        var repoMock = new Mock<IAppareilRepository>();
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new CreerAppareilHandler(repoMock.Object, uowMock.Object);
        var commande = new CreerAppareilCommand(Guid.NewGuid(), Guid.NewGuid(), "Tablette", "android", "empreinte-abc");

        await handler.Handle(commande, CancellationToken.None);

        repoMock.Verify(r => r.Ajouter(It.Is<Domain.Entities.Appareil>(a => a.EmpreinteMaterielle == "empreinte-abc")), Times.Once);
    }

    /// <summary>Depuis Task 12 (correctif C4), une empreinte différente de la principale
    /// n'écrase plus celle-ci : elle alimente l'emplacement secondaire. Régression trouvée
    /// pendant Task 14 : le test vérifiait encore l'ANCIEN comportement (écrasement), et le
    /// bug réel sous-jacent était que le contrôle de "changement" avant persistance ne
    /// regardait que EmpreinteMaterielle — un changement purement secondaire n'était donc
    /// jamais sauvegardé par la boucle de synchro ordinaire (CreerAppareilHandler, appelé à
    /// chaque cycle), alors que la machine copiée est plus susceptible de synchroniser que
    /// de se reconnecter. Corrigé en étendant le contrôle de changement à EmpreinteSecondaire.</summary>
    [Fact]
    public async Task Handle_une_empreinte_differente_alimente_lemplacement_secondaire_et_persiste()
    {
        var appareilId = Guid.NewGuid();
        var etablissementId = Guid.NewGuid();
        var appareilExistant = new Domain.Entities.Appareil(appareilId, etablissementId, "Tablette", "android");
        appareilExistant.EnregistrerContact("empreinte-abc", DateTime.UtcNow);
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(appareilId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appareilExistant);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new CreerAppareilHandler(repoMock.Object, uowMock.Object);
        var commande = new CreerAppareilCommand(appareilId, etablissementId, "Tablette", "android", "empreinte-xyz");

        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal("empreinte-abc", appareilExistant.EmpreinteMaterielle);
        Assert.Equal("empreinte-xyz", appareilExistant.EmpreinteSecondaire);
        uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_sans_empreinte_ne_modifie_rien_sur_un_appareil_existant()
    {
        var appareilId = Guid.NewGuid();
        var etablissementId = Guid.NewGuid();
        var appareilExistant = new Domain.Entities.Appareil(appareilId, etablissementId, "Tablette", "android");
        appareilExistant.EnregistrerContact("empreinte-abc", DateTime.UtcNow);
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(appareilId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appareilExistant);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new CreerAppareilHandler(repoMock.Object, uowMock.Object);
        var commande = new CreerAppareilCommand(appareilId, etablissementId, "Tablette", "android");

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(appareilId, id);
        Assert.Equal("empreinte-abc", appareilExistant.EmpreinteMaterielle);
        // Idempotent comme avant : ni Ajouter ni EnregistrerAsync si rien ne change réellement.
        uowMock.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
