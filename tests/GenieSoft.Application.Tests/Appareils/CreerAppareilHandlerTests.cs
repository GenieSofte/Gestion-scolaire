using GenieSoft.Application.Appareils.Commands.CreerAppareil;
using GenieSoft.Domain.Enums;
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

    // ---- Critique #2 (2e revue finale du 2026-10-13) : une empreinte déjà connue sur un
    // AUTRE AppareilId (réinstallation, fichier appareil-id.txt supprimé...) doit hériter
    // de son état, pas repartir sur un cycle EnAttente/72h frais. ----

    [Fact]
    public async Task Handle_nouvel_appareilid_herite_du_refus_dune_empreinte_deja_refusee()
    {
        var etablissementId = Guid.NewGuid();
        var nouvelAppareilId = Guid.NewGuid();
        var ancienAppareil = new Domain.Entities.Appareil(Guid.NewGuid(), etablissementId, "Ancien poste", "android");
        ancienAppareil.EnregistrerContact("empreinte-fixe", DateTime.UtcNow);
        ancienAppareil.Refuser(DateTime.UtcNow);

        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(nouvelAppareilId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Domain.Entities.Appareil?)null);
        repoMock.Setup(r => r.ObtenirParEmpreinteAsync(etablissementId, "empreinte-fixe", It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ancienAppareil);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new CreerAppareilHandler(repoMock.Object, uowMock.Object);
        var commande = new CreerAppareilCommand(nouvelAppareilId, etablissementId, "Nouveau poste (réinstallation)", "android", "empreinte-fixe");

        await handler.Handle(commande, CancellationToken.None);

        repoMock.Verify(r => r.Ajouter(It.Is<Domain.Entities.Appareil>(a =>
            a.Id == nouvelAppareilId && a.StatutLicence == StatutLicenceAppareil.Refuse)), Times.Once);
    }

    [Fact]
    public async Task Handle_nouvel_appareilid_herite_de_lautorisation_dune_empreinte_deja_autorisee()
    {
        var etablissementId = Guid.NewGuid();
        var nouvelAppareilId = Guid.NewGuid();
        var ancienAppareil = new Domain.Entities.Appareil(Guid.NewGuid(), etablissementId, "Ancien poste", "android");
        ancienAppareil.EnregistrerContact("empreinte-fixe", DateTime.UtcNow);
        ancienAppareil.Valider(DateTime.UtcNow);

        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(nouvelAppareilId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Domain.Entities.Appareil?)null);
        repoMock.Setup(r => r.ObtenirParEmpreinteAsync(etablissementId, "empreinte-fixe", It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ancienAppareil);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new CreerAppareilHandler(repoMock.Object, uowMock.Object);
        var commande = new CreerAppareilCommand(nouvelAppareilId, etablissementId, "Nouveau poste (réinstallation)", "android", "empreinte-fixe");

        await handler.Handle(commande, CancellationToken.None);

        repoMock.Verify(r => r.Ajouter(It.Is<Domain.Entities.Appareil>(a =>
            a.Id == nouvelAppareilId && a.StatutLicence == StatutLicenceAppareil.Autorise)), Times.Once);
    }

    /// <summary>Garde de non-régression : une empreinte sans aucun précédent (cas courant,
    /// vraie première installation) ne doit toujours produire qu'une ligne EnAttente
    /// normale, avec son propre délai de grâce frais.</summary>
    [Fact]
    public async Task Handle_empreinte_sans_precedent_cree_toujours_une_ligne_enattente_normale()
    {
        var etablissementId = Guid.NewGuid();
        var appareilId = Guid.NewGuid();
        var repoMock = new Mock<IAppareilRepository>();
        repoMock.Setup(r => r.ObtenirParIdAsync(appareilId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Domain.Entities.Appareil?)null);
        repoMock.Setup(r => r.ObtenirParEmpreinteAsync(etablissementId, "empreinte-inedite", It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Domain.Entities.Appareil?)null);
        var uowMock = new Mock<IUnitOfWork>();
        var handler = new CreerAppareilHandler(repoMock.Object, uowMock.Object);
        var commande = new CreerAppareilCommand(appareilId, etablissementId, "Premier poste", "android", "empreinte-inedite");

        await handler.Handle(commande, CancellationToken.None);

        repoMock.Verify(r => r.Ajouter(It.Is<Domain.Entities.Appareil>(a =>
            a.Id == appareilId && a.StatutLicence == StatutLicenceAppareil.EnAttente)), Times.Once);
    }
}
