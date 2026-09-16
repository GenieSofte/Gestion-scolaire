using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.Synchronisation;

public class PousserChangementsHandlerTests
{
    private static JsonElement VersJsonElement(object? valeur) => JsonSerializer.SerializeToElement(valeur);

    [Fact]
    public async Task Handle_cree_un_eleve_a_partir_d_un_changement_de_creation()
    {
        var etablissementId = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();
        var statutEleveId = Guid.NewGuid();
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("eleve", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntiteBase?)null);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "eleve", enregistrementId, "Creation",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.Eleve.NumeroMatricule)] = VersJsonElement("NE-LSA-2026-0999"),
                [nameof(GenieSoft.Domain.Entities.Eleve.Prenom)] = VersJsonElement("Test"),
                [nameof(GenieSoft.Domain.Entities.Eleve.Nom)] = VersJsonElement("Élève"),
                [nameof(GenieSoft.Domain.Entities.Eleve.DateNaissance)] = VersJsonElement(new DateTime(2012, 1, 1)),
                [nameof(GenieSoft.Domain.Entities.Eleve.StatutEleveId)] = VersJsonElement(statutEleveId),
                [nameof(GenieSoft.Domain.Entities.Eleve.Sexe)] = VersJsonElement((string?)null),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(GenieSoft.Domain.Entities.Eleve.NumeroMatricule)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.Eleve.Prenom)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.Eleve.Nom)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.Eleve.DateNaissance)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.Eleve.StatutEleveId)] = DateTime.UtcNow,
            });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Single(resultats);
        Assert.Equal("Applique", resultats[0].Statut);
        registre.Verify(r => r.Ajouter(It.Is<EntiteBase>(x => x is GenieSoft.Domain.Entities.Eleve && ((GenieSoft.Domain.Entities.Eleve)x).NumeroMatricule == "NE-LSA-2026-0999")), Times.Once);
        changementsServeur.Verify(c => c.Ajouter(It.IsAny<GenieSoft.Domain.Entities.ChangementServeur>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ignore_un_changement_deja_applique_idempotence()
    {
        var etablissementId = Guid.NewGuid();
        var idChangementClient = Guid.NewGuid();
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();
        changementsServeur.Setup(c => c.ExisteAvecIdChangementClientAsync(etablissementId, idChangementClient, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var changement = new ChangementEntrantDto(
            idChangementClient, "eleve", Guid.NewGuid(), "Creation",
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Applique", resultats[0].Statut);
        registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);
        changementsServeur.Verify(c => c.Ajouter(It.IsAny<GenieSoft.Domain.Entities.ChangementServeur>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_une_modification_visant_un_autre_etablissement()
    {
        // Frontière de tenant : le registre générique cherche par clé primaire
        // seule. Sans contrôle, un client authentifié pour l'établissement X
        // modifierait la ligne d'un établissement Y en devinant son GUID.
        var etablissementAppelant = Guid.NewGuid();
        var etablissementEtranger = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();

        var eleveEtranger = new GenieSoft.Domain.Entities.Eleve(
            etablissementEtranger, "NE-ETR-0001", "Autre", "Établissement", new DateTime(2012, 1, 1), Guid.NewGuid());

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("eleve", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(eleveEtranger);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "eleve", enregistrementId, "Modification",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.Eleve.Prenom)] = VersJsonElement("Pirate"),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(GenieSoft.Domain.Entities.Eleve.Prenom)] = DateTime.UtcNow,
            });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementAppelant, Guid.NewGuid(), [changement]);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(
            () => handler.Handle(commande, CancellationToken.None));

        Assert.Equal("Autre", eleveEtranger.Prenom);
        changementsServeur.Verify(c => c.Ajouter(It.IsAny<GenieSoft.Domain.Entities.ChangementServeur>()), Times.Never);
    }

    [Fact]
    public async Task Handle_force_l_etablissement_du_jeton_a_la_creation()
    {
        // L'EtablissementId d'une création ne vient JAMAIS de la charge utile
        // du client : c'est celui du jeton qui fait foi.
        var etablissementAppelant = Guid.NewGuid();
        var etablissementRevendiqueParLeClient = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("eleve", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntiteBase?)null);

        EntiteBase? entiteAjoutee = null;
        registre.Setup(r => r.Ajouter(It.IsAny<EntiteBase>()))
            .Callback<EntiteBase>(e => entiteAjoutee = e);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "eleve", enregistrementId, "Creation",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.Eleve.EtablissementId)] = VersJsonElement(etablissementRevendiqueParLeClient),
                [nameof(GenieSoft.Domain.Entities.Eleve.NumeroMatricule)] = VersJsonElement("NE-LSA-2026-0001"),
                [nameof(GenieSoft.Domain.Entities.Eleve.Prenom)] = VersJsonElement("Test"),
                [nameof(GenieSoft.Domain.Entities.Eleve.Nom)] = VersJsonElement("Tenant"),
                [nameof(GenieSoft.Domain.Entities.Eleve.DateNaissance)] = VersJsonElement(new DateTime(2012, 1, 1)),
                [nameof(GenieSoft.Domain.Entities.Eleve.StatutEleveId)] = VersJsonElement(Guid.NewGuid()),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(GenieSoft.Domain.Entities.Eleve.EtablissementId)] = DateTime.UtcNow.AddYears(10),
                [nameof(GenieSoft.Domain.Entities.Eleve.NumeroMatricule)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.Eleve.Prenom)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.Eleve.Nom)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.Eleve.DateNaissance)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.Eleve.StatutEleveId)] = DateTime.UtcNow,
            });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementAppelant, Guid.NewGuid(), [changement]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Applique", resultats[0].Statut);
        var eleveAjoute = Assert.IsType<GenieSoft.Domain.Entities.Eleve>(entiteAjoutee);
        Assert.Equal(etablissementAppelant, eleveAjoute.EtablissementId);
        Assert.NotEqual(etablissementRevendiqueParLeClient, eleveAjoute.EtablissementId);
    }

    [Fact]
    public async Task Handle_accepte_une_modification_du_meme_etablissement()
    {
        // Contre-preuve du contrôle de tenant : une ligne correctement
        // rattachée à l'établissement appelant passe toujours.
        var etablissementId = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();

        var eleve = new GenieSoft.Domain.Entities.Eleve(
            etablissementId, "NE-LSA-2026-0002", "Ancien", "Nom", new DateTime(2012, 1, 1), Guid.NewGuid());

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("eleve", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(eleve);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "eleve", enregistrementId, "Modification",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.Eleve.Prenom)] = VersJsonElement("Nouveau"),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(GenieSoft.Domain.Entities.Eleve.Prenom)] = DateTime.UtcNow,
            });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Fusionne", resultats[0].Statut);
        Assert.Equal("Nouveau", eleve.Prenom);
    }

    [Fact]
    public async Task Handle_ignore_une_tentative_de_reaffectation_d_etablissement_en_modification()
    {
        // Variante du même contournement : la ligne appartient bien à
        // l'appelant, mais la charge utile tente de la déplacer chez un autre
        // établissement en poussant le champ EtablissementId.
        var etablissementId = Guid.NewGuid();
        var etablissementCible = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();

        var eleve = new GenieSoft.Domain.Entities.Eleve(
            etablissementId, "NE-LSA-2026-0003", "Ancien", "Nom", new DateTime(2012, 1, 1), Guid.NewGuid());

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("eleve", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(eleve);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "eleve", enregistrementId, "Modification",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.Eleve.EtablissementId)] = VersJsonElement(etablissementCible),
                [nameof(GenieSoft.Domain.Entities.Eleve.Prenom)] = VersJsonElement("Nouveau"),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(GenieSoft.Domain.Entities.Eleve.EtablissementId)] = DateTime.UtcNow.AddYears(10),
                [nameof(GenieSoft.Domain.Entities.Eleve.Prenom)] = DateTime.UtcNow,
            });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Fusionne", resultats[0].Statut);
        Assert.Equal(etablissementId, eleve.EtablissementId);
        Assert.Equal("Nouveau", eleve.Prenom);
        // La fusion a bien tourné (Prenom horodaté) mais le champ usurpé a été
        // écarté avant d'y entrer.
        var horodatagesApres = eleve.ObtenirHorodatagesChamps();
        Assert.Contains(nameof(GenieSoft.Domain.Entities.Eleve.Prenom), horodatagesApres.Keys);
        Assert.DoesNotContain(nameof(GenieSoft.Domain.Entities.Eleve.EtablissementId), horodatagesApres.Keys);
    }

    [Fact]
    public async Task Handle_rejette_une_table_non_synchronisable()
    {
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();

        // ChangementServeur est l'infrastructure du mécanisme de synchronisation
        // lui-même (le journal append-only) — contrairement aux entités de
        // structure scolaire (ex. Tuteur, prévue au lot 2), elle ne deviendra
        // jamais une entité synchronisable au sens de ce registre.
        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "changementserveur", Guid.NewGuid(), "Creation",
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());
        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [changement]);

        await Assert.ThrowsAsync<NotSupportedException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_force_l_etablissement_du_jeton_a_la_creation_d_une_entite_hybride()
    {
        var etablissementAppelant = Guid.NewGuid();
        var etablissementRevendique = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("statuteleve", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntiteBase?)null);

        EntiteBase? entiteAjoutee = null;
        registre.Setup(r => r.Ajouter(It.IsAny<EntiteBase>()))
            .Callback<EntiteBase>(e => entiteAjoutee = e);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "statuteleve", enregistrementId, "Creation",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.StatutEleve.EtablissementId)] = VersJsonElement(etablissementRevendique),
                [nameof(GenieSoft.Domain.Entities.StatutEleve.Code)] = VersJsonElement("PERSO-TEST"),
                [nameof(GenieSoft.Domain.Entities.StatutEleve.Libelle)] = VersJsonElement("Statut personnalisé"),
                [nameof(GenieSoft.Domain.Entities.StatutEleve.Systeme)] = VersJsonElement(false),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(GenieSoft.Domain.Entities.StatutEleve.EtablissementId)] = DateTime.UtcNow.AddYears(10),
                [nameof(GenieSoft.Domain.Entities.StatutEleve.Code)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.StatutEleve.Libelle)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.StatutEleve.Systeme)] = DateTime.UtcNow,
            });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementAppelant, Guid.NewGuid(), [changement]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Applique", resultats[0].Statut);
        var statutAjoute = Assert.IsType<GenieSoft.Domain.Entities.StatutEleve>(entiteAjoutee);
        Assert.Equal(etablissementAppelant, statutAjoute.EtablissementId);
        Assert.NotEqual(etablissementRevendique, statutAjoute.EtablissementId);
    }

    [Fact]
    public async Task Handle_refuse_une_modification_d_une_entite_hybride_visant_un_autre_etablissement()
    {
        var etablissementAppelant = Guid.NewGuid();
        var etablissementEtranger = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();

        var statutEtranger = new GenieSoft.Domain.Entities.StatutEleve("ETR-TEST", "Statut étranger", systeme: false, etablissementEtranger);

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("statuteleve", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(statutEtranger);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "statuteleve", enregistrementId, "Modification",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.StatutEleve.Libelle)] = VersJsonElement("Pirate"),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(GenieSoft.Domain.Entities.StatutEleve.Libelle)] = DateTime.UtcNow,
            });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementAppelant, Guid.NewGuid(), [changement]);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(
            () => handler.Handle(commande, CancellationToken.None));

        Assert.Equal("Statut étranger", statutEtranger.Libelle);
    }

    [Fact]
    public async Task Handle_accepte_une_modification_d_une_ligne_systeme_quel_que_soit_l_etablissement_appelant()
    {
        var etablissementAppelant = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();

        var statutSysteme = new GenieSoft.Domain.Entities.StatutEleve("SYS-TEST", "Statut système", systeme: true, etablissementId: null);

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var uow = new Mock<IUnitOfWork>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("statuteleve", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(statutSysteme);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "statuteleve", enregistrementId, "Modification",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.StatutEleve.Libelle)] = VersJsonElement("Libellé mis à jour"),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(GenieSoft.Domain.Entities.StatutEleve.Libelle)] = DateTime.UtcNow,
            });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementAppelant, Guid.NewGuid(), [changement]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Fusionne", resultats[0].Statut);
        Assert.Equal("Libellé mis à jour", statutSysteme.Libelle);
    }
}
