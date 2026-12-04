using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.Synchronisation;

public class PousserChangementsHandlerTests
{
    private static JsonElement VersJsonElement(object? valeur) => JsonSerializer.SerializeToElement(valeur);

    /// <summary>Le handler appelle _uow.EntitesSynchroniseesEnCours.Add/.Clear() (RAPPORT.md
    /// §83) — un Mock&lt;IUnitOfWork&gt; non configuré renvoie null pour cette propriété en
    /// lecture seule et ferait planter le handler d'un NullReferenceException sans rapport
    /// avec ce que chaque test vérifie réellement.</summary>
    private static Mock<IUnitOfWork> CreerMockUow()
    {
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        return uow;
    }

    [Fact]
    public async Task Handle_cree_un_eleve_a_partir_d_un_changement_de_creation()
    {
        var etablissementId = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();
        var statutEleveId = Guid.NewGuid();
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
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

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement], Permissions: ["eleve.creer"]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Single(resultats);
        Assert.Equal("Applique", resultats[0].Statut);
        registre.Verify(r => r.Ajouter(It.Is<EntiteBase>(x => x is GenieSoft.Domain.Entities.Eleve && ((GenieSoft.Domain.Entities.Eleve)x).NumeroMatricule == "NE-LSA-2026-0999")), Times.Once);
        changementsServeur.Verify(c => c.Ajouter(It.IsAny<GenieSoft.Domain.Entities.ChangementServeur>()), Times.Once);
        journalAudit.Verify(j => j.Ajouter(It.IsAny<GenieSoft.Domain.Entities.JournalAudit>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ignore_un_changement_deja_applique_idempotence()
    {
        var etablissementId = Guid.NewGuid();
        var idChangementClient = Guid.NewGuid();
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
        var horloge = new Mock<IDateTimeProvider>();
        changementsServeur.Setup(c => c.ExisteAvecIdChangementClientAsync(etablissementId, idChangementClient, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var changement = new ChangementEntrantDto(
            idChangementClient, "eleve", Guid.NewGuid(), "Creation",
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement], Permissions: ["eleve.creer"]);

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
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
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

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementAppelant, Guid.NewGuid(), [changement], Permissions: ["eleve.modifier"]);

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
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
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

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementAppelant, Guid.NewGuid(), [changement], Permissions: ["eleve.creer"]);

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
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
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

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement], Permissions: ["eleve.modifier"]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Fusionne", resultats[0].Statut);
        Assert.Equal("Nouveau", eleve.Prenom);
        journalAudit.Verify(j => j.Ajouter(It.IsAny<GenieSoft.Domain.Entities.JournalAudit>()), Times.Never);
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
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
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

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement], Permissions: ["eleve.modifier"]);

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

    // ---- C1 résiduel (2e revue finale du 2026-10-13) : la table appareil entière est
    // bloquée au push, pas seulement ses champs de licence individuels ----

    [Fact]
    public async Task TraiterChangementAsync_creation_appareil_est_rejetee_integralement()
    {
        // Un établissement authentifié pour SA propre requête tente d'auto-valider son
        // appareil dès la création, en poussant StatutLicence=Autorise. Avant correctif,
        // seuls les champs de licence étaient retirés ; désormais la table entière est
        // interdite au push (CreerAppareilCommand/EnregistrerContactLicenceAppareilCommand
        // sont les seuls points d'écriture légitimes) — aucune création d'appareil ne doit
        // jamais être acceptée depuis un client.
        var etablissementId = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "appareil", enregistrementId, "Creation",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.Appareil.NomAppareil)] = VersJsonElement("Tablette-Test"),
                [nameof(GenieSoft.Domain.Entities.Appareil.TypeAppareil)] = VersJsonElement("Tablette"),
                [nameof(GenieSoft.Domain.Entities.Appareil.StatutLicence)] = VersJsonElement(GenieSoft.Domain.Enums.StatutLicenceAppareil.Autorise),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(GenieSoft.Domain.Entities.Appareil.NomAppareil)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.Appareil.TypeAppareil)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.Appareil.StatutLicence)] = DateTime.UtcNow,
            });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement]);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(commande, CancellationToken.None));

        registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);
        changementsServeur.Verify(c => c.Ajouter(It.IsAny<GenieSoft.Domain.Entities.ChangementServeur>()), Times.Never);
    }

    [Fact]
    public async Task TraiterChangementAsync_modification_appareil_est_rejetee_integralement()
    {
        // Même principe en modification : même un champ anodin sur un appareil existant
        // doit être rejeté — la table entière est serveur-autoritaire, pas seulement ses
        // 8 champs de licence.
        var etablissementId = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();
        var appareil = new GenieSoft.Domain.Entities.Appareil(enregistrementId, etablissementId, "Tablette", "Tablette");

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "appareil", enregistrementId, "Modification",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.Appareil.StatutLicence)] = VersJsonElement(GenieSoft.Domain.Enums.StatutLicenceAppareil.Autorise),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(GenieSoft.Domain.Entities.Appareil.StatutLicence)] = DateTime.UtcNow.AddYears(10),
            });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement]);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(commande, CancellationToken.None));

        Assert.Equal(GenieSoft.Domain.Enums.StatutLicenceAppareil.EnAttente, appareil.StatutLicence);
        registre.Verify(r => r.ObtenirParIdAsync("appareil", It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        changementsServeur.Verify(c => c.Ajouter(It.IsAny<GenieSoft.Domain.Entities.ChangementServeur>()), Times.Never);
    }

    // ---- Faille de contournement RBAC découverte le 2026-10-17 : utilisateur et
    // utilisateurrole sont bloqués intégralement au push, comme appareil ----

    [Fact]
    public async Task TraiterChangementAsync_modification_utilisateur_est_rejetee_integralement()
    {
        // Avant correctif, un compte avec seulement "synchronisation.pousser" (donc tout
        // rôle non-admin, une fois le socle de permissions de synchro accordé) pouvait
        // pousser une Modification sur "utilisateur" pour désactiver/réactiver n'importe
        // quel compte, y compris l'Administrateur — en contournant entièrement
        // UtilisateursController et son [RequierPermission("utilisateur.desactiver")].
        var etablissementId = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "utilisateur", enregistrementId, "Modification",
            new Dictionary<string, JsonElement> { ["EstActif"] = VersJsonElement(false) },
            new Dictionary<string, DateTime> { ["EstActif"] = DateTime.UtcNow });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement]);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(commande, CancellationToken.None));

        registre.Verify(r => r.ObtenirParIdAsync("utilisateur", It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        changementsServeur.Verify(c => c.Ajouter(It.IsAny<GenieSoft.Domain.Entities.ChangementServeur>()), Times.Never);
    }

    [Fact]
    public async Task TraiterChangementAsync_modification_utilisateurrole_est_rejetee_integralement()
    {
        // Même principe pour "utilisateurrole" : un compte avec seulement
        // "synchronisation.pousser" pouvait pousser un changement de rôle vers
        // Administrateur pour n'importe quel compte, sans jamais passer par
        // AssignerRoleUtilisateurHandler ni son contrôle de permission dédié.
        var etablissementId = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "utilisateurrole", enregistrementId, "Modification",
            new Dictionary<string, JsonElement> { ["RoleId"] = VersJsonElement(Guid.NewGuid()) },
            new Dictionary<string, DateTime> { ["RoleId"] = DateTime.UtcNow });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement]);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(commande, CancellationToken.None));

        registre.Verify(r => r.ObtenirParIdAsync("utilisateurrole", It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        changementsServeur.Verify(c => c.Ajouter(It.IsAny<GenieSoft.Domain.Entities.ChangementServeur>()), Times.Never);
    }

    [Fact]
    public async Task TraiterChangementAsync_creation_appareil_avec_datecreation_forgee_est_rejetee()
    {
        // Ferme l'exploit précis décrit par la 2e revue finale : une Création poussée
        // passe par FusionChampsHelper.CreerEtAppliquer, qui contourne le constructeur du
        // domaine et peut positionner N'IMPORTE QUEL champ public par réflexion — y compris
        // DateCreation, sur laquelle Appareil.EstBloque se replie quand DateDebutAttente est
        // nul (ligne neuve). Une DateCreation forgée loin dans le futur rendrait
        // "maintenant - DateCreation" négatif et l'appareil jamais bloqué. Avec la table
        // entière rejetée au push, ce payload n'atteint plus jamais FusionChampsHelper.
        var etablissementId = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);

        var dateCreationForgee = DateTime.UtcNow.AddYears(50);
        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "appareil", enregistrementId, "Creation",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.Appareil.NomAppareil)] = VersJsonElement("Tablette-Test"),
                [nameof(GenieSoft.Domain.Entities.Appareil.TypeAppareil)] = VersJsonElement("Tablette"),
                [nameof(EntiteBase.DateCreation)] = VersJsonElement(dateCreationForgee),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(GenieSoft.Domain.Entities.Appareil.NomAppareil)] = DateTime.UtcNow,
                [nameof(GenieSoft.Domain.Entities.Appareil.TypeAppareil)] = DateTime.UtcNow,
                [nameof(EntiteBase.DateCreation)] = DateTime.UtcNow,
            });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement]);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(commande, CancellationToken.None));

        registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);
    }

    [Fact]
    public async Task TraiterChangementAsync_modification_etablissement_ignore_maxappareils_pousse()
    {
        // Même principe pour le futur quota d'appareils : MaxAppareils n'est pas encore lu
        // par la logique de blocage en V1, mais il ne doit déjà jamais être poussable par un
        // client, pour ne pas avoir à ajouter cette protection le jour où le quota devient actif.
        // EntiteEtablissementHelper résout l'Etablissement par SON PROPRE Id (cas
        // particulier, Tâche 7 : l'entité EST l'établissement) — l'établissement appelant
        // doit donc être lui-même pour passer la frontière de tenant.
        var etablissement = new GenieSoft.Domain.Entities.Etablissement(
            Guid.NewGuid(), "École Test", GenieSoft.Domain.Enums.Secteur.Prive);
        var etablissementId = etablissement.Id;
        var enregistrementId = etablissement.Id;

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("etablissement", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(etablissement);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "etablissement", enregistrementId, "Modification",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.Etablissement.MaxAppareils)] = VersJsonElement(999),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(GenieSoft.Domain.Entities.Etablissement.MaxAppareils)] = DateTime.UtcNow,
            });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement], Permissions: ["etablissement.modifier"]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Fusionne", resultats[0].Statut);
        Assert.Null(etablissement.MaxAppareils);
        var horodatagesApres = etablissement.ObtenirHorodatagesChamps();
        Assert.DoesNotContain(nameof(GenieSoft.Domain.Entities.Etablissement.MaxAppareils), horodatagesApres.Keys);
    }

    [Fact]
    public async Task TraiterChangementAsync_modification_etablissement_ignore_la_cle_de_verification_des_cartes_poussee()
    {
        // RAPPORT.md §127.7, lot 6 : un poste qui changerait la clé ferait passer ses propres fausses cartes, et rendrait « fausses » toutes les vraies.
        var etablissement = new GenieSoft.Domain.Entities.Etablissement(Guid.NewGuid(), "École Test", GenieSoft.Domain.Enums.Secteur.Prive);
        var cle = etablissement.CleVerificationCarte;
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("etablissement", etablissement.Id, It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);
        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "etablissement", etablissement.Id, "Modification",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.Etablissement.CleVerificationCarte)] = VersJsonElement(new string('a', 64)),
            },
            new Dictionary<string, DateTime> { [nameof(GenieSoft.Domain.Entities.Etablissement.CleVerificationCarte)] = DateTime.UtcNow.AddDays(1) });
        var handler = new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, CreerMockUow().Object, horloge.Object);

        await handler.Handle(new PousserChangementsCommand(etablissement.Id, Guid.NewGuid(), [changement], Permissions: ["etablissement.modifier"]), CancellationToken.None);

        Assert.Equal(cle, etablissement.CleVerificationCarte);
    }

    [Fact]
    public async Task TraiterChangementAsync_un_poste_ne_peut_ni_deverrouiller_ni_quitter_la_numerotation_automatique()
    {
        // RAPPORT.md §139 : une fois des numéros attribués, le retour à la saisie manuelle est interdit, même par la synchronisation générique.
        var etablissement = new GenieSoft.Domain.Entities.Etablissement(Guid.NewGuid(), "École Test", GenieSoft.Domain.Enums.Secteur.Prive);
        etablissement.DefinirNumerotationMatricule(true, GenieSoft.Domain.Regles.FormatMatricule.ParDefaut, DateTime.UtcNow);
        etablissement.VerrouillerMatriculeAutomatique(DateTime.UtcNow);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("etablissement", etablissement.Id, It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);
        var handler = new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, CreerMockUow().Object, horloge.Object);
        ChangementEntrantDto Changement(string champ, bool valeur) => new(
            Guid.NewGuid(), "etablissement", etablissement.Id, "Modification",
            new Dictionary<string, JsonElement> { [champ] = VersJsonElement(valeur) },
            new Dictionary<string, DateTime> { [champ] = DateTime.UtcNow.AddDays(1) });

        await handler.Handle(new PousserChangementsCommand(etablissement.Id, Guid.NewGuid(),
            [Changement(nameof(GenieSoft.Domain.Entities.Etablissement.MatriculeAutomatiqueVerrouille), false)], Permissions: ["etablissement.modifier"]),
            CancellationToken.None);
        Assert.True(etablissement.MatriculeAutomatiqueVerrouille);

        var ex = await Assert.ThrowsAsync<DomainException>(() => handler.Handle(new PousserChangementsCommand(etablissement.Id, Guid.NewGuid(),
            [Changement(nameof(GenieSoft.Domain.Entities.Etablissement.GenerationMatriculeAutomatique), false)], Permissions: ["etablissement.modifier"]),
            CancellationToken.None));
        Assert.Equal(GenieSoft.Domain.Regles.ReglesMatricule.MessageRetourManuelInterdit, ex.Message);
    }

    [Theory]
    [InlineData(nameof(GenieSoft.Domain.Entities.Etablissement.CoefficientConduite), 0)]
    [InlineData(nameof(GenieSoft.Domain.Entities.Etablissement.NoteConduiteParDefaut), 21)]
    public async Task TraiterChangementAsync_un_poste_ne_peut_pas_pousser_une_conduite_hors_bornes(string champ, int valeur)
    {
        // Spec 2026-11-06 : la fusion par réflexion contourne ModifierParametresAcademiques, le serveur rejoue donc les bornes.
        var etablissement = new GenieSoft.Domain.Entities.Etablissement(Guid.NewGuid(), "École Test", GenieSoft.Domain.Enums.Secteur.Prive);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync("etablissement", etablissement.Id, It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var handler = new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, CreerMockUow().Object, horloge.Object);
        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "etablissement", etablissement.Id, "Modification",
            new Dictionary<string, JsonElement> { [champ] = VersJsonElement((decimal)valeur) },
            new Dictionary<string, DateTime> { [champ] = DateTime.UtcNow.AddDays(1) });

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new PousserChangementsCommand(etablissement.Id, Guid.NewGuid(), [changement], Permissions: ["etablissement.modifier"]), CancellationToken.None));
    }

    [Fact]
    public async Task TraiterChangementAsync_modifier_les_reglages_de_l_etablissement_sans_etablissement_modifier_est_refuse()
    {
        // Tour de sécurité du 2026-10-28 : sur le poste, les réglages exigent etablissement.modifier (ou etablissement.signature_gerer pour
        // la signature de la carte). Sans revérification, un poste trafiqué lèverait le blocage des bulletins impayés pour n'importe quel compte.
        var etablissement = new GenieSoft.Domain.Entities.Etablissement(Guid.NewGuid(), "École Test", GenieSoft.Domain.Enums.Secteur.Prive);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync("etablissement", etablissement.Id, It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var handler = new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, CreerMockUow().Object, horloge.Object);
        ChangementEntrantDto Changement() => new(
            Guid.NewGuid(), "etablissement", etablissement.Id, "Modification",
            new Dictionary<string, JsonElement> { [nameof(GenieSoft.Domain.Entities.Etablissement.Nom)] = VersJsonElement("École Renommée") },
            new Dictionary<string, DateTime> { [nameof(GenieSoft.Domain.Entities.Etablissement.Nom)] = DateTime.UtcNow.AddDays(1) });

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new PousserChangementsCommand(etablissement.Id, Guid.NewGuid(), [Changement()], Permissions: ["note.creer"]), CancellationToken.None));

        await handler.Handle(
            new PousserChangementsCommand(etablissement.Id, Guid.NewGuid(), [Changement()], Permissions: ["etablissement.modifier"]), CancellationToken.None);
        Assert.Equal("École Renommée", etablissement.Nom);
    }

    /// <summary>Justification d'une absence (tour de sécurité du 2026-10-28) : sur le poste, elle exige presence.justifier ; la poussée le
    /// revérifie, sinon un poste trafiqué ferait passer une absence « justifiée » par n'importe quel compte.</summary>
    private static (PousserChangementsHandler Handler, GenieSoft.Domain.Entities.Presence Presence, Mock<IUnitOfWork> Uow) PreparerPresence()
    {
        var presence = new GenieSoft.Domain.Entities.Presence(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new DateTime(2026, 10, 1), GenieSoft.Domain.Enums.StatutPresence.Absent);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync("presence", presence.Id, It.IsAny<CancellationToken>())).ReturnsAsync(presence);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = CreerMockUow();
        var handler = new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, uow.Object, horloge.Object);
        return (handler, presence, uow);
    }

    private static ChangementEntrantDto ChangementPresence(Guid id, string typeOperation, string champ, object? valeur) => new(
        Guid.NewGuid(), "presence", id, typeOperation,
        new Dictionary<string, JsonElement> { [champ] = VersJsonElement(valeur) },
        new Dictionary<string, DateTime> { [champ] = DateTime.UtcNow.AddDays(1) });

    [Fact]
    public async Task TraiterChangementAsync_justifier_une_absence_sans_presence_justifier_est_refuse()
    {
        var (handler, presence, uow) = PreparerPresence();
        var changement = ChangementPresence(presence.Id, "Modification",
            nameof(GenieSoft.Domain.Entities.Presence.JustificationStatut), GenieSoft.Domain.Enums.StatutJustification.Justifiee);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new PousserChangementsCommand(presence.EtablissementId, Guid.NewGuid(), [changement], Permissions: ["presence.creer"]), CancellationToken.None));
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task TraiterChangementAsync_justifier_une_absence_avec_presence_justifier_est_accepte()
    {
        var (handler, presence, _) = PreparerPresence();
        var changement = ChangementPresence(presence.Id, "Modification",
            nameof(GenieSoft.Domain.Entities.Presence.JustificationStatut), GenieSoft.Domain.Enums.StatutJustification.Justifiee);

        await handler.Handle(
            new PousserChangementsCommand(presence.EtablissementId, Guid.NewGuid(), [changement], Permissions: ["presence.justifier"]), CancellationToken.None);
        Assert.Equal(GenieSoft.Domain.Enums.StatutJustification.Justifiee, presence.JustificationStatut);
    }

    [Fact]
    public async Task TraiterChangementAsync_corriger_l_appel_sans_toucher_a_la_justification_reste_permis_sans_presence_justifier()
    {
        // L'appel (statut Présent/Absent/Retard) ne demande pas presence.justifier sur le poste : la poussée ne l'exige pas non plus.
        var (handler, presence, _) = PreparerPresence();
        var changement = ChangementPresence(presence.Id, "Modification",
            nameof(GenieSoft.Domain.Entities.Presence.Statut), GenieSoft.Domain.Enums.StatutPresence.Retard);

        await handler.Handle(new PousserChangementsCommand(presence.EtablissementId, Guid.NewGuid(), [changement], Permissions: ["presence.modifier"]), CancellationToken.None);
        Assert.Equal(GenieSoft.Domain.Enums.StatutPresence.Retard, presence.Statut);
    }

    [Fact]
    public async Task TraiterChangementAsync_creer_une_presence_deja_justifiee_sans_presence_justifier_est_refuse()
    {
        // Le poste crée toujours une présence sans justification : une création déjà justifiée est le même contournement.
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var handler = new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, CreerMockUow().Object, horloge.Object);
        var maintenant = DateTime.UtcNow;
        var changement = new ChangementEntrantDto(Guid.NewGuid(), "presence", Guid.NewGuid(), "Creation",
            new Dictionary<string, JsonElement>
            {
                ["EleveId"] = VersJsonElement(Guid.NewGuid()),
                ["ClasseId"] = VersJsonElement(Guid.NewGuid()),
                ["Date"] = VersJsonElement(new DateTime(2026, 10, 1)),
                ["Statut"] = VersJsonElement(GenieSoft.Domain.Enums.StatutPresence.Absent),
                ["JustificationStatut"] = VersJsonElement(GenieSoft.Domain.Enums.StatutJustification.Justifiee),
            },
            new Dictionary<string, DateTime>
            {
                ["EleveId"] = maintenant, ["ClasseId"] = maintenant, ["Date"] = maintenant, ["Statut"] = maintenant, ["JustificationStatut"] = maintenant,
            });

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [changement]), CancellationToken.None));
        registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);
    }

    [Fact]
    public async Task TraiterChangementAsync_modification_etablissement_ignore_reactivation_poussee()
    {
        // Correctif Critique (revue finale du plan, 2026-10-13) : sans ce retrait,
        // l'Administrateur de l'établissement suspendu lui-même — qui détient la
        // permission synchronisation.pousser utilisée par la boucle de synchro
        // ordinaire, et dont le jeton reste valide jusqu'à 8h après la suspension —
        // pourrait pousser une Modification avec EstSuspendu=false et un horodatage
        // plus récent que celui de la suspension, que la fusion générique par réflexion
        // appliquerait silencieusement : une auto-réactivation qui annulerait
        // purement et simplement la fonctionnalité. EntiteEtablissementHelper résout
        // l'Etablissement par SON PROPRE Id (cas particulier, Tâche 7 : l'entité EST
        // l'établissement) — l'établissement appelant doit donc être lui-même pour
        // passer la frontière de tenant.
        var dateSuspension = new DateTime(2026, 10, 1, 12, 0, 0, DateTimeKind.Utc);
        var etablissement = new GenieSoft.Domain.Entities.Etablissement(
            Guid.NewGuid(), "École Test", GenieSoft.Domain.Enums.Secteur.Prive);
        etablissement.Suspendre("Impayé", dateSuspension);
        var etablissementId = etablissement.Id;
        var enregistrementId = etablissement.Id;

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("etablissement", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(etablissement);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "etablissement", enregistrementId, "Modification",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.Etablissement.EstSuspendu)] = VersJsonElement(false),
                [nameof(GenieSoft.Domain.Entities.Etablissement.MotifSuspension)] = VersJsonElement((string?)null),
                [nameof(GenieSoft.Domain.Entities.Etablissement.DateSuspension)] = VersJsonElement((DateTime?)null),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(GenieSoft.Domain.Entities.Etablissement.EstSuspendu)] = dateSuspension.AddDays(1),
                [nameof(GenieSoft.Domain.Entities.Etablissement.MotifSuspension)] = dateSuspension.AddDays(1),
                [nameof(GenieSoft.Domain.Entities.Etablissement.DateSuspension)] = dateSuspension.AddDays(1),
            });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement], Permissions: ["etablissement.modifier"]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Fusionne", resultats[0].Statut);
        Assert.True(etablissement.EstSuspendu);
        Assert.Equal("Impayé", etablissement.MotifSuspension);
        var horodatagesApres = etablissement.ObtenirHorodatagesChamps();
        Assert.DoesNotContain(nameof(GenieSoft.Domain.Entities.Etablissement.EstSuspendu), horodatagesApres.Keys);
        Assert.DoesNotContain(nameof(GenieSoft.Domain.Entities.Etablissement.MotifSuspension), horodatagesApres.Keys);
        Assert.DoesNotContain(nameof(GenieSoft.Domain.Entities.Etablissement.DateSuspension), horodatagesApres.Keys);
    }

    [Fact]
    public async Task TraiterChangementAsync_modification_etablissement_ignore_la_copie_du_pays_mais_applique_les_mentions()
    {
        // RAPPORT.md §127.10 : la copie de la fiche du pays (nom, couleurs, régions, sigle de la direction régionale) vient
        // du référentiel, géré par le dashboard de contrôle ; un poste ne doit jamais pouvoir la réécrire. Les mentions
        // officielles, elles, appartiennent à l'école : elles passent.
        var etablissement = new GenieSoft.Domain.Entities.Etablissement(Guid.NewGuid(), "École Test", GenieSoft.Domain.Enums.Secteur.Prive);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync("etablissement", etablissement.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(etablissement);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var date = new DateTime(2026, 10, 23, 12, 0, 0, DateTimeKind.Utc);

        var champsPays = new[]
        {
            nameof(GenieSoft.Domain.Entities.Etablissement.NomPays),
            nameof(GenieSoft.Domain.Entities.Etablissement.CouleursDrapeau),
            nameof(GenieSoft.Domain.Entities.Etablissement.RegionsPays),
            nameof(GenieSoft.Domain.Entities.Etablissement.LibelleDirectionRegionalePays),
        };
        var champs = champsPays.ToDictionary(c => c, _ => VersJsonElement("falsifié"));
        champs[nameof(GenieSoft.Domain.Entities.Etablissement.IntituleEtat)] = VersJsonElement("République du Niger");
        var horodatages = champs.Keys.ToDictionary(c => c, _ => date);

        var handler = new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, CreerMockUow().Object, horloge.Object);
        var resultats = await handler.Handle(new PousserChangementsCommand(etablissement.Id, Guid.NewGuid(),
            [new ChangementEntrantDto(Guid.NewGuid(), "etablissement", etablissement.Id, "Modification", champs, horodatages)], Permissions: ["etablissement.modifier"]),
            CancellationToken.None);

        Assert.Equal("Fusionne", resultats[0].Statut);
        Assert.Null(etablissement.NomPays);
        Assert.Null(etablissement.CouleursDrapeau);
        Assert.Null(etablissement.RegionsPays);
        Assert.Null(etablissement.LibelleDirectionRegionalePays);
        Assert.Equal("République du Niger", etablissement.IntituleEtat);
    }

    [Fact]
    public async Task Handle_rejette_une_table_non_synchronisable()
    {
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
        var horloge = new Mock<IDateTimeProvider>();

        // ChangementServeur est l'infrastructure du mécanisme de synchronisation
        // lui-même (le journal append-only) — contrairement aux entités de
        // structure scolaire (ex. Tuteur, prévue au lot 2), elle ne deviendra
        // jamais une entité synchronisable au sens de ce registre.
        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "changementserveur", Guid.NewGuid(), "Creation",
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());
        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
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
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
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

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementAppelant, Guid.NewGuid(), [changement], Permissions: ["statut_eleve.creer"]);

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

        var statutEtranger = new GenieSoft.Domain.Entities.TypeEvaluation("ETR", "Type étranger", systeme: false, etablissementEtranger);

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("typeevaluation", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(statutEtranger);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "typeevaluation", enregistrementId, "Modification",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.TypeEvaluation.Libelle)] = VersJsonElement("Pirate"),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(GenieSoft.Domain.Entities.TypeEvaluation.Libelle)] = DateTime.UtcNow,
            });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementAppelant, Guid.NewGuid(), [changement], Permissions: ["type_evaluation.modifier"]);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(
            () => handler.Handle(commande, CancellationToken.None));

        Assert.Equal("Type étranger", statutEtranger.Libelle);
    }

    [Fact]
    public async Task Handle_refuse_une_modification_d_une_ligne_systeme_partagee_par_toutes_les_ecoles()
    {
        var etablissementAppelant = Guid.NewGuid();
        var enregistrementId = Guid.NewGuid();

        var statutSysteme = new GenieSoft.Domain.Entities.TypeEvaluation("SYS", "Statut système", systeme: true, etablissementId: null);

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("typeevaluation", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(statutSysteme);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "typeevaluation", enregistrementId, "Modification",
            new Dictionary<string, JsonElement>
            {
                [nameof(GenieSoft.Domain.Entities.TypeEvaluation.Libelle)] = VersJsonElement("Libellé mis à jour"),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(GenieSoft.Domain.Entities.TypeEvaluation.Libelle)] = DateTime.UtcNow,
            });

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        // Tour de sécurité du 2026-10-28 : une ligne système est commune à toutes les écoles. Aucun poste ne la modifie (le domaine
        // refuse) : l'accepter laissait un compte d'une seule école changer les données de toutes.
        var commande = new PousserChangementsCommand(etablissementAppelant, Guid.NewGuid(), [changement], Permissions: ["type_evaluation.modifier"]);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));

        Assert.Equal("Statut système", statutSysteme.Libelle);
    }

    // ---- Isolation par élément (VersionProtocole >= 2) ----

    private static ChangementEntrantDto CreationEleve(Guid enregistrementId) => new(
        Guid.NewGuid(), "eleve", enregistrementId, "Creation",
        new Dictionary<string, JsonElement>
        {
            [nameof(GenieSoft.Domain.Entities.Eleve.NumeroMatricule)] = VersJsonElement("NE-" + enregistrementId.ToString("N")[..6]),
            [nameof(GenieSoft.Domain.Entities.Eleve.Prenom)] = VersJsonElement("Test"),
            [nameof(GenieSoft.Domain.Entities.Eleve.Nom)] = VersJsonElement("Iso"),
            [nameof(GenieSoft.Domain.Entities.Eleve.DateNaissance)] = VersJsonElement(new DateTime(2012, 1, 1)),
            [nameof(GenieSoft.Domain.Entities.Eleve.StatutEleveId)] = VersJsonElement(Guid.NewGuid()),
        },
        new Dictionary<string, DateTime>
        {
            [nameof(GenieSoft.Domain.Entities.Eleve.NumeroMatricule)] = DateTime.UtcNow,
            [nameof(GenieSoft.Domain.Entities.Eleve.Prenom)] = DateTime.UtcNow,
            [nameof(GenieSoft.Domain.Entities.Eleve.Nom)] = DateTime.UtcNow,
            [nameof(GenieSoft.Domain.Entities.Eleve.DateNaissance)] = DateTime.UtcNow,
            [nameof(GenieSoft.Domain.Entities.Eleve.StatutEleveId)] = DateTime.UtcNow,
        });

    private static ChangementEntrantDto CreationPaiement(Guid enregistrementId, Guid eleveId, decimal montant, Guid? enregistrePar) => new(
        Guid.NewGuid(), "paiement", enregistrementId, "Creation",
        new Dictionary<string, JsonElement>
        {
            [nameof(GenieSoft.Domain.Entities.Paiement.EleveId)] = VersJsonElement(eleveId),
            [nameof(GenieSoft.Domain.Entities.Paiement.EcheancierId)] = VersJsonElement(Guid.NewGuid()),
            [nameof(GenieSoft.Domain.Entities.Paiement.Montant)] = VersJsonElement(montant),
            [nameof(GenieSoft.Domain.Entities.Paiement.ModePaiementId)] = VersJsonElement(Guid.NewGuid()),
            [nameof(GenieSoft.Domain.Entities.Paiement.DatePaiement)] = VersJsonElement(DateTime.UtcNow),
            [nameof(GenieSoft.Domain.Entities.Paiement.EnregistrePar)] = VersJsonElement(enregistrePar),
        },
        new Dictionary<string, DateTime>
        {
            [nameof(GenieSoft.Domain.Entities.Paiement.EleveId)] = DateTime.UtcNow,
            [nameof(GenieSoft.Domain.Entities.Paiement.EcheancierId)] = DateTime.UtcNow,
            [nameof(GenieSoft.Domain.Entities.Paiement.Montant)] = DateTime.UtcNow,
            [nameof(GenieSoft.Domain.Entities.Paiement.ModePaiementId)] = DateTime.UtcNow,
            [nameof(GenieSoft.Domain.Entities.Paiement.DatePaiement)] = DateTime.UtcNow,
            [nameof(GenieSoft.Domain.Entities.Paiement.EnregistrePar)] = DateTime.UtcNow,
        });

    private static ChangementEntrantDto CreationRecu(Guid enregistrementId, Guid eleveId, decimal montant, Guid? emisPar) => new(
        Guid.NewGuid(), "recu", enregistrementId, "Creation",
        new Dictionary<string, JsonElement>
        {
            [nameof(GenieSoft.Domain.Entities.Recu.NumeroRecu)] = VersJsonElement("REC-PUSH-0001"),
            [nameof(GenieSoft.Domain.Entities.Recu.EleveId)] = VersJsonElement(eleveId),
            [nameof(GenieSoft.Domain.Entities.Recu.Montant)] = VersJsonElement(montant),
            [nameof(GenieSoft.Domain.Entities.Recu.DateEmission)] = VersJsonElement(DateTime.UtcNow),
            [nameof(GenieSoft.Domain.Entities.Recu.EmisPar)] = VersJsonElement(emisPar),
        },
        new Dictionary<string, DateTime>
        {
            [nameof(GenieSoft.Domain.Entities.Recu.NumeroRecu)] = DateTime.UtcNow,
            [nameof(GenieSoft.Domain.Entities.Recu.EleveId)] = DateTime.UtcNow,
            [nameof(GenieSoft.Domain.Entities.Recu.Montant)] = DateTime.UtcNow,
            [nameof(GenieSoft.Domain.Entities.Recu.DateEmission)] = DateTime.UtcNow,
            [nameof(GenieSoft.Domain.Entities.Recu.EmisPar)] = DateTime.UtcNow,
        });

    private sealed class Contexte
    {
        public Mock<IRegistreEntitesSynchronisables> Registre { get; } = new();
        public Mock<IUnitOfWork> Uow { get; } = CreerMockUow();
        public Mock<IJournalAuditRepository> JournalAudit { get; } = new();
        public PousserChangementsHandler Handler { get; }

        /// <summary>École dont tout compte cité comme auteur fait partie (AUDIT Y8).</summary>
        public Guid Ecole { get; } = Guid.NewGuid();

        public Contexte()
        {
            var horloge = new Mock<IDateTimeProvider>();
            horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
            Registre.Setup(r => r.ObtenirParIdAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((EntiteBase?)null);
            Registre.Setup(r => r.ObtenirParIdAsync("utilisateur", It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => new GenieSoft.Domain.Entities.Utilisateur(Ecole, "auteur", "hash", "Auteur"));
            Handler = new PousserChangementsHandler(
                Registre.Object, new Mock<IChangementServeurRepository>().Object,
                new Mock<IJournalConflitRepository>().Object, JournalAudit.Object, Uow.Object, horloge.Object);
        }
    }

    [Fact]
    public async Task Handle_mode2_un_element_en_echec_ne_fait_pas_perdre_les_autres()
    {
        var c = new Contexte();
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
        c.Registre.Setup(r => r.ObtenirParIdAsync("eleve", ids[1], It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DomainException("ligne défectueuse"));
        var commande = new PousserChangementsCommand(
            Guid.NewGuid(), Guid.NewGuid(), ids.Select(CreationEleve).ToList(), VersionProtocole: 2, Permissions: ["eleve.creer"]);

        var resultats = await c.Handler.Handle(commande, CancellationToken.None);

        Assert.Equal(new[] { "Applique", "Rejete", "Applique" }, resultats.Select(r => r.Statut));
        Assert.False(string.IsNullOrWhiteSpace(resultats[1].Motif));
        c.Uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
        c.Uow.Verify(u => u.AbandonnerChangements(), Times.Once);
    }

    [Fact]
    public async Task Handle_mode2_un_echec_d_enregistrement_donne_un_seul_resultat_Rejete_pour_cet_element()
    {
        var c = new Contexte();
        var changements = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() }.Select(CreationEleve).ToList();
        var appels = 0;
        c.Uow.Setup(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()))
            .Returns(() => ++appels == 2 ? throw new InvalidOperationException("doublon") : Task.FromResult(0));
        var commande = new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), changements, VersionProtocole: 2, Permissions: ["eleve.creer"]);

        var resultats = await c.Handler.Handle(commande, CancellationToken.None);

        Assert.Equal(3, resultats.Count);
        Assert.Equal(new[] { "Applique", "Rejete", "Applique" }, resultats.Select(r => r.Statut));
        Assert.Equal(changements.Select(x => x.IdChangementClient), resultats.Select(r => r.IdChangementClient));
    }

    [Fact]
    public async Task Handle_mode2_tous_reussis_enregistre_chaque_changement()
    {
        var c = new Contexte();
        var commande = new PousserChangementsCommand(
            Guid.NewGuid(), Guid.NewGuid(),
            new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() }.Select(CreationEleve).ToList(), VersionProtocole: 2, Permissions: ["eleve.creer"]);

        var resultats = await c.Handler.Handle(commande, CancellationToken.None);

        Assert.All(resultats, r => Assert.Equal("Applique", r.Statut));
        c.Uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Exactly(3));
        c.Uow.Verify(u => u.AbandonnerChangements(), Times.Never);
    }

    [Fact]
    public async Task Handle_mode1_reste_atomique_une_exception_remonte_sans_rien_enregistrer()
    {
        var c = new Contexte();
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
        c.Registre.Setup(r => r.ObtenirParIdAsync("eleve", ids[1], It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DomainException("ligne défectueuse"));
        var commande = new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), ids.Select(CreationEleve).ToList());

        await Assert.ThrowsAsync<DomainException>(() => c.Handler.Handle(commande, CancellationToken.None));

        c.Uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
        c.Uow.Verify(u => u.AbandonnerChangements(), Times.Never);
    }

    [Fact]
    public async Task Handle_mode2_tronque_le_motif_a_300_caracteres()
    {
        var c = new Contexte();
        var id = Guid.NewGuid();
        c.Registre.Setup(r => r.ObtenirParIdAsync("eleve", id, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DomainException(new string('x', 1000)));
        var commande = new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [CreationEleve(id)], VersionProtocole: 2, Permissions: ["eleve.creer"]);

        var resultats = await c.Handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Rejete", resultats[0].Statut);
        Assert.Equal(300, resultats[0].Motif!.Length);
    }

    [Fact]
    public async Task Handle_mode2_ne_convertit_pas_une_annulation_en_rejet()
    {
        var c = new Contexte();
        var id = Guid.NewGuid();
        c.Registre.Setup(r => r.ObtenirParIdAsync("eleve", id, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());
        var commande = new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [CreationEleve(id)], VersionProtocole: 2, Permissions: ["eleve.creer"]);

        await Assert.ThrowsAsync<OperationCanceledException>(() => c.Handler.Handle(commande, CancellationToken.None));
    }

    // ---- Tour de sécurité du 2026-10-28 : rôles, droits et paiements ----

    [Theory]
    [InlineData("role", "Creation")]
    [InlineData("role", "Modification")]
    [InlineData("rolepermission", "Creation")]
    [InlineData("rolepermission", "Modification")]
    [InlineData("permission", "Creation")]
    [InlineData("permission", "Modification")]
    public async Task Handle_refuse_toute_poussee_sur_les_roles_et_les_droits(string table, string typeOperation)
    {
        // Aucun poste n'écrit ces tables : un lien rôle → droit poussé ferait d'un enseignant un administrateur.
        var c = new Contexte();
        var changement = new ChangementEntrantDto(Guid.NewGuid(), table, Guid.NewGuid(), typeOperation,
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());

        await Assert.ThrowsAsync<DomainException>(() => c.Handler.Handle(
            new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [changement], Permissions: ["utilisateur.gerer", "etablissement.modifier"]),
            CancellationToken.None));
        c.Registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_un_paiement_pousse_sans_paiement_creer()
    {
        // Sinon un enseignant ferait passer les frais d'un élève pour payés (et lèverait le blocage de son bulletin).
        var c = new Contexte();
        var commande = new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(),
            [CreationPaiement(Guid.NewGuid(), Guid.NewGuid(), 15000m, Guid.NewGuid())], Permissions: ["note.creer"]);

        await Assert.ThrowsAsync<DomainException>(() => c.Handler.Handle(commande, CancellationToken.None));
        c.Registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_un_recu_pousse_sans_paiement_creer()
    {
        var c = new Contexte();
        var commande = new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(),
            [CreationRecu(Guid.NewGuid(), Guid.NewGuid(), 15000m, Guid.NewGuid())]);

        await Assert.ThrowsAsync<DomainException>(() => c.Handler.Handle(commande, CancellationToken.None));
        c.Registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);
    }

    [Theory]
    [InlineData("paiement")]
    public async Task Handle_refuse_toute_modification_d_un_paiement_ou_d_un_recu(string table)
    {
        // Le poste crée paiement et reçu en un seul enregistrement ; un paiement ne se modifie jamais (un reçu : voir VerifierAnnulationRecu).
        // Même avec paiement.creer, changer le montant d'un paiement déjà enregistré est refusé.
        var c = new Contexte();
        var changement = new ChangementEntrantDto(Guid.NewGuid(), table, Guid.NewGuid(), "Modification",
            new Dictionary<string, JsonElement> { ["Montant"] = VersJsonElement(1m) },
            new Dictionary<string, DateTime> { ["Montant"] = DateTime.UtcNow });

        await Assert.ThrowsAsync<DomainException>(() => c.Handler.Handle(
            new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [changement], Permissions: ["paiement.creer", "recu.annuler"]),
            CancellationToken.None));
    }

    // ---- Travail 16 : un reçu poussé en modification ne peut que passer à « annulé » ----

    private static (string, Guid, Guid?, decimal, DateTime, bool) EtatRecu(GenieSoft.Domain.Entities.Recu r) =>
        (r.NumeroRecu, r.EleveId, r.PaiementId, r.Montant, r.DateEmission, r.Annule);

    [Fact]
    public void VerifierAnnulationRecu_accepte_le_passage_a_annule_avec_un_motif()
    {
        var recu = new GenieSoft.Domain.Entities.Recu(Guid.NewGuid(), "REC-1", Guid.NewGuid(), null, 5000m, null, DateTime.UtcNow, null);
        var avant = EtatRecu(recu);
        recu.Annuler("Erreur de saisie", DateTime.UtcNow);

        PousserChangementsHandler.VerifierAnnulationRecu(recu, avant);
    }

    [Fact]
    public void VerifierAnnulationRecu_refuse_un_reçu_qui_reste_valable_ou_deja_annule()
    {
        var recu = new GenieSoft.Domain.Entities.Recu(Guid.NewGuid(), "REC-1", Guid.NewGuid(), null, 5000m, null, DateTime.UtcNow, null);
        Assert.Throws<DomainException>(() => PousserChangementsHandler.VerifierAnnulationRecu(recu, EtatRecu(recu)));

        recu.Annuler("Erreur de saisie", DateTime.UtcNow);
        Assert.Throws<DomainException>(() => PousserChangementsHandler.VerifierAnnulationRecu(recu, EtatRecu(recu)));
    }

    [Fact]
    public void VerifierAnnulationRecu_refuse_un_montant_change()
    {
        var recu = new GenieSoft.Domain.Entities.Recu(Guid.NewGuid(), "REC-1", Guid.NewGuid(), null, 5000m, null, DateTime.UtcNow, null);
        var avant = EtatRecu(recu) with { Item4 = 9000m };
        recu.Annuler("Erreur de saisie", DateTime.UtcNow);

        Assert.Throws<DomainException>(() => PousserChangementsHandler.VerifierAnnulationRecu(recu, avant));
    }

    [Theory]
    [InlineData("Creation")]
    [InlineData("Modification")]
    public async Task Handle_refuse_une_synthese_financiere_poussee_sans_paiement_creer(string typeOperation)
    {
        // La synthèse (payé, solde, statut) n'est écrite que par l'enregistrement d'un paiement.
        var c = new Contexte();
        var changement = new ChangementEntrantDto(Guid.NewGuid(), "synthesefinanciereeleve", Guid.NewGuid(), typeOperation,
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());

        await Assert.ThrowsAsync<DomainException>(() => c.Handler.Handle(
            new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [changement], Permissions: ["eleve.modifier"]), CancellationToken.None));
    }

    // ---- Synchronisation fermée par défaut (plan du 2026-10-28, tâche 3) ----

    private static readonly string[] TousLesDroitsUsuels =
        ["etablissement.modifier", "eleve.creer", "eleve.modifier", "presence.creer", "presence.modifier", "note.creer", "bulletin.publier"];

    [Theory]
    [InlineData("alerteabsence")]
    [InlineData("autorisationsortie")]
    [InlineData("baremenotation")]
    [InlineData("documenteleve")]
    [InlineData("historiquescolaire")]
    [InlineData("incidentdisciplinaire")]
    [InlineData("journalconflit")]
    [InlineData("journalsynchronisation")]
    [InlineData("lignebulletin")]
    [InlineData("motifabsence")]
    [InlineData("sanction")]
    [InlineData("syntheseperiodeeleve")]
    [InlineData("typedocument")]
    [InlineData("typeincident")]
    [InlineData("typesanction")]
    public async Task Handle_refuse_une_table_qu_aucun_poste_n_ecrit(string table)
    {
        // Ces tables s'écrivent par le serveur (en ligne) ou jamais : un poste qui les pousse est trafiqué, quels que soient ses droits.
        foreach (var operation in new[] { "Creation", "Modification" })
        {
            var c = new Contexte();
            var changement = new ChangementEntrantDto(Guid.NewGuid(), table, Guid.NewGuid(), operation,
                new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());

            await Assert.ThrowsAsync<DomainException>(() => c.Handler.Handle(
                new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [changement], Permissions: TousLesDroitsUsuels), CancellationToken.None));
            c.Registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);
        }
    }

    [Theory]
    [InlineData("bulletin")]
    [InlineData("etablissement")]
    [InlineData("synthesebulletin")]
    public async Task Handle_refuse_la_creation_d_une_table_creee_par_le_serveur(string table)
    {
        // Bulletins générés en ligne ; établissement créé par l'amorçage du serveur.
        var c = new Contexte();
        var changement = new ChangementEntrantDto(Guid.NewGuid(), table, Guid.NewGuid(), "Creation",
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());

        await Assert.ThrowsAsync<DomainException>(() => c.Handler.Handle(
            new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [changement], Permissions: TousLesDroitsUsuels), CancellationToken.None));
    }

    [Theory]
    [InlineData("inscription")]
    [InlineData("coefficientmatiere")]
    [InlineData("tuteur")]
    [InlineData("journalaudit")]
    [InlineData("historiquepresence")]
    public async Task Handle_refuse_la_modification_d_une_table_que_le_poste_ne_fait_que_creer(string table)
    {
        // Un journal d'audit, un historique ou une inscription ne se réécrivent pas après coup.
        var c = new Contexte();
        var changement = new ChangementEntrantDto(Guid.NewGuid(), table, Guid.NewGuid(), "Modification",
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());

        await Assert.ThrowsAsync<DomainException>(() => c.Handler.Handle(
            new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [changement], Permissions: TousLesDroitsUsuels), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_creer_un_eleve_exige_eleve_creer()
    {
        var refuse = new Contexte();
        await Assert.ThrowsAsync<DomainException>(() => refuse.Handler.Handle(
            new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [CreationEleve(Guid.NewGuid())], Permissions: ["note.creer"]),
            CancellationToken.None));
        refuse.Registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);

        var accepte = new Contexte();
        var resultats = await accepte.Handler.Handle(
            new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [CreationEleve(Guid.NewGuid())], Permissions: ["eleve.creer"]),
            CancellationToken.None);
        Assert.Equal("Applique", resultats[0].Statut);
    }

    [Fact]
    public async Task Handle_faire_l_appel_exige_presence_creer()
    {
        var maintenant = DateTime.UtcNow;
        ChangementEntrantDto Appel() => new(Guid.NewGuid(), "presence", Guid.NewGuid(), "Creation",
            new Dictionary<string, JsonElement>
            {
                ["EleveId"] = VersJsonElement(Guid.NewGuid()),
                ["ClasseId"] = VersJsonElement(Guid.NewGuid()),
                ["Date"] = VersJsonElement(new DateTime(2026, 10, 1)),
                ["Statut"] = VersJsonElement(GenieSoft.Domain.Enums.StatutPresence.Absent),
            },
            new Dictionary<string, DateTime> { ["EleveId"] = maintenant, ["ClasseId"] = maintenant, ["Date"] = maintenant, ["Statut"] = maintenant });

        var refuse = new Contexte();
        await Assert.ThrowsAsync<DomainException>(() => refuse.Handler.Handle(
            new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [Appel()], Permissions: ["note.creer"]), CancellationToken.None));

        var accepte = new Contexte();
        var resultats = await accepte.Handler.Handle(
            new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [Appel()], Permissions: ["presence.creer"]), CancellationToken.None);
        Assert.Equal("Applique", resultats[0].Statut);
    }

    // ---- Angle mort de la synchro : audit des paiements/reçus poussés hors ligne ----

    [Fact]
    public async Task Handle_push_creation_paiement_audite_avec_lutilisateur_de_la_ligne()
    {
        var c = new Contexte();
        var enregistrementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var enregistrePar = Guid.NewGuid();
        var commande = new PousserChangementsCommand(
            c.Ecole, Guid.NewGuid(), [CreationPaiement(enregistrementId, eleveId, 15000m, enregistrePar)], VersionProtocole: 2, Permissions: ["paiement.creer"]);

        var resultats = await c.Handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Applique", resultats[0].Statut);
        c.JournalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a =>
            a.UtilisateurId == enregistrePar
            && a.Module == ModulesAudit.Paiement
            && a.Action == ActionsAudit.Creation
            && a.TypeEntite == nameof(GenieSoft.Domain.Entities.Paiement)
            && a.EntiteId == enregistrementId
            && a.NouvellesValeurs!.Contains("15000")
            && a.NouvellesValeurs!.Contains(eleveId.ToString()))), Times.Once);
    }

    [Fact]
    public async Task Handle_push_creation_paiement_sans_utilisateur_sur_la_ligne_utilise_lutilisateur_de_la_requete()
    {
        var c = new Contexte();
        var enregistrementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var utilisateurRequete = Guid.NewGuid();
        var commande = new PousserChangementsCommand(
            Guid.NewGuid(), Guid.NewGuid(), [CreationPaiement(enregistrementId, eleveId, 15000m, enregistrePar: null)],
            VersionProtocole: 2, Permissions: ["paiement.creer"], UtilisateurId: utilisateurRequete);

        await c.Handler.Handle(commande, CancellationToken.None);

        c.JournalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a => a.UtilisateurId == utilisateurRequete)), Times.Once);
    }

    [Fact]
    public async Task Handle_push_creation_paiement_sans_aucun_utilisateur_connu_naudite_rien()
    {
        var c = new Contexte();
        var enregistrementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var commande = new PousserChangementsCommand(
            Guid.NewGuid(), Guid.NewGuid(), [CreationPaiement(enregistrementId, eleveId, 15000m, enregistrePar: null)], VersionProtocole: 2, Permissions: ["paiement.creer"]);

        var resultats = await c.Handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Applique", resultats[0].Statut);
        c.JournalAudit.Verify(j => j.Ajouter(It.IsAny<GenieSoft.Domain.Entities.JournalAudit>()), Times.Never);
    }

    [Fact]
    public async Task Handle_push_creation_recu_audite_avec_emispar()
    {
        var c = new Contexte();
        var enregistrementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var emisPar = Guid.NewGuid();
        var commande = new PousserChangementsCommand(
            c.Ecole, Guid.NewGuid(), [CreationRecu(enregistrementId, eleveId, 15000m, emisPar)], VersionProtocole: 2, Permissions: ["paiement.creer"]);

        await c.Handler.Handle(commande, CancellationToken.None);

        c.JournalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a =>
            a.UtilisateurId == emisPar
            && a.Module == ModulesAudit.Recu
            && a.Action == ActionsAudit.Creation
            && a.TypeEntite == nameof(GenieSoft.Domain.Entities.Recu)
            && a.EntiteId == enregistrementId)), Times.Once);
    }

    [Fact]
    public async Task Handle_push_creation_paiement_rejouee_entite_deja_existante_naudite_rien()
    {
        var c = new Contexte();
        var enregistrementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var etablissementId = Guid.NewGuid();
        var paiementExistant = new GenieSoft.Domain.Entities.Paiement(
            etablissementId, eleveId, Guid.NewGuid(), 15000m, DateTime.UtcNow, Guid.NewGuid(), null, Guid.NewGuid());
        c.Registre.Setup(r => r.ObtenirParIdAsync("paiement", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(paiementExistant);
        var commande = new PousserChangementsCommand(
            etablissementId, Guid.NewGuid(), [CreationPaiement(enregistrementId, eleveId, 15000m, Guid.NewGuid())], VersionProtocole: 2, Permissions: ["paiement.creer"]);

        var resultats = await c.Handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Applique", resultats[0].Statut);
        c.JournalAudit.Verify(j => j.Ajouter(It.IsAny<GenieSoft.Domain.Entities.JournalAudit>()), Times.Never);
    }

    [Fact]
    public async Task Handle_mode2_un_paiement_rejete_nest_pas_audite()
    {
        var c = new Contexte();
        var idOk = Guid.NewGuid();
        var idRejete = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        c.Registre.Setup(r => r.ObtenirParIdAsync("paiement", idRejete, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DomainException("ligne défectueuse"));
        var commande = new PousserChangementsCommand(
            c.Ecole, Guid.NewGuid(),
            [CreationPaiement(idOk, eleveId, 15000m, Guid.NewGuid()), CreationPaiement(idRejete, eleveId, 15000m, Guid.NewGuid())],
            VersionProtocole: 2, Permissions: ["paiement.creer"]);

        var resultats = await c.Handler.Handle(commande, CancellationToken.None);

        Assert.Equal(new[] { "Applique", "Rejete" }, resultats.Select(r => r.Statut));
        c.JournalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a => a.EntiteId == idOk)), Times.Once);
        c.JournalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a => a.EntiteId == idRejete)), Times.Never);
    }

    /// <summary>
    /// Complète le test précédent, qui injecte l'échec AVANT même que le
    /// hook d'audit ne s'exécute (l'entité n'est jamais ajoutée non plus) —
    /// il ne prouve donc pas qu'une ligne d'audit déjà ajoutée à l'unité de
    /// travail est bien écartée avec le reste. Ici, le 2e élément va bien
    /// jusqu'à `_journalAudit.Ajouter` (comme le 1er, qui réussit) : seul
    /// `EnregistrerAsync` échoue APRÈS coup, ce que le mock `IUnitOfWork`
    /// peut simuler. Avec un mock, on ne peut pas observer un "retrait" de
    /// `Ajouter` (il n'y a pas d'état partagé à interroger) ; ce test prouve
    /// donc seulement que l'échec ferme la boucle strictement après l'ajout
    /// de l'audit (fermant l'angle mort temporel identifié en revue), et
    /// que `AbandonnerChangements` est bien appelé une fois pour cet
    /// élément. La garantie réelle de non-persistance de la ligne d'audit
    /// (même transaction EF, `ChangeTracker.Clear()` retire l'entité ET
    /// l'audit ajoutés ensemble) est prouvée contre un vrai contexte EF/
    /// Postgres dans
    /// GenieSoft.Infrastructure.Tests.PousserChangementsHandlerJournalisationTests
    /// (aucun fake in-memory `IUnitOfWork`/`IJournalAuditRepository` couplé
    /// n'existe dans ce projet de tests unitaires).
    /// </summary>
    [Fact]
    public async Task Handle_mode2_paiement_rejete_a_lenregistrement_laudit_a_bien_ete_ajoute_avant_labandon()
    {
        var c = new Contexte();
        var idOk = Guid.NewGuid();
        var idRejeteApresAudit = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var appels = 0;
        c.Uow.Setup(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()))
            .Returns(() => ++appels == 2 ? throw new InvalidOperationException("doublon") : Task.FromResult(0));
        var commande = new PousserChangementsCommand(
            c.Ecole, Guid.NewGuid(),
            [CreationPaiement(idOk, eleveId, 15000m, Guid.NewGuid()), CreationPaiement(idRejeteApresAudit, eleveId, 15000m, Guid.NewGuid())],
            VersionProtocole: 2, Permissions: ["paiement.creer"]);

        var resultats = await c.Handler.Handle(commande, CancellationToken.None);

        Assert.Equal(new[] { "Applique", "Rejete" }, resultats.Select(r => r.Statut));
        // L'audit du 2e élément a bien été ajouté à l'unité de travail avant
        // que son EnregistrerAsync n'échoue — la défaillance survient
        // strictement APRÈS l'ajout, jamais avant.
        c.JournalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a => a.EntiteId == idRejeteApresAudit)), Times.Once);
        c.Uow.Verify(u => u.AbandonnerChangements(), Times.Once);
    }

    // ---- RAPPORT.md §83 : EntitesSynchroniseesEnCours autour de l'application d'un changement reçu ----

    /// <summary>Bug réel trouvé sur des données de production (RAPPORT.md §83) : un paiement
    /// enregistré par un client, effacé silencieusement après une synchronisation, parce que
    /// HorodatageChampsInterceptor réhorodatait sans condition tout champ d'une entité matérialisée
    /// par FusionChampsHelper lors de l'application d'un changement poussé — écrasant l'horodatage
    /// que la fusion venait de poser l'instant d'avant. L'entité matérialisée doit être présente
    /// dans EntitesSynchroniseesEnCours PENDANT chaque EnregistrerAsync (c'est l'intercepteur,
    /// câblé sur le DbContext réel, qui lit cet ensemble — hors de portée d'un mock IUnitOfWork,
    /// donc vérifié ici seulement au niveau du handler ; la preuve bout-en-bout contre un vrai
    /// GenieSoftDbContext/Postgres vit dans SynchronisationBoutEnBoutTests).</summary>
    [Fact]
    public async Task Handle_mode2_liste_chaque_entite_dans_EntitesSynchroniseesEnCours_pendant_son_enregistrement_puis_vide_lensemble()
    {
        var c = new Contexte();
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid() };
        // Capture l'entité elle-même (pas seulement un compte) : une régression qui
        // mettrait la MAUVAISE entité dans l'ensemble (ex. un futur effet de bord ajouté
        // par erreur) laisserait Count == 1 sans que ce soit le bon Eleve.
        var entitesPendantEnregistrement = new List<GenieSoft.Domain.Entities.Eleve>();
        c.Uow.Setup(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                var entite = Assert.Single(c.Uow.Object.EntitesSynchroniseesEnCours);
                entitesPendantEnregistrement.Add(Assert.IsType<GenieSoft.Domain.Entities.Eleve>(entite));
                return Task.FromResult(0);
            });
        var commande = new PousserChangementsCommand(
            Guid.NewGuid(), Guid.NewGuid(), ids.Select(CreationEleve).ToList(), VersionProtocole: 2, Permissions: ["eleve.creer"]);

        await c.Handler.Handle(commande, CancellationToken.None);

        Assert.Equal(2, entitesPendantEnregistrement.Count);
        Assert.Equal(ids, entitesPendantEnregistrement.Select(e => e.Id));
        Assert.Empty(c.Uow.Object.EntitesSynchroniseesEnCours);
    }

    [Fact]
    public async Task Handle_mode1_liste_lentite_dans_EntitesSynchroniseesEnCours_pendant_lenregistrement_puis_vide_lensemble()
    {
        var c = new Contexte();
        int? tailleePendantEnregistrement = null;
        c.Uow.Setup(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                tailleePendantEnregistrement = c.Uow.Object.EntitesSynchroniseesEnCours.Count;
                return Task.FromResult(0);
            });
        var commande = new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [CreationEleve(Guid.NewGuid())], Permissions: ["eleve.creer"]);

        await c.Handler.Handle(commande, CancellationToken.None);

        Assert.Equal(1, tailleePendantEnregistrement);
        Assert.Empty(c.Uow.Object.EntitesSynchroniseesEnCours);
    }

    /// <summary>L'ensemble ne doit jamais rester peuplé après un rejet — sinon toute sauvegarde
    /// suivante dans le même processus (y compris sans rapport avec la synchro, si une entité
    /// non liée recyclait la même référence) perdrait à tort son horodatage normal.</summary>
    [Fact]
    public async Task Handle_mode2_vide_EntitesSynchroniseesEnCours_meme_apres_un_rejet()
    {
        var c = new Contexte();
        var id = Guid.NewGuid();
        c.Registre.Setup(r => r.ObtenirParIdAsync("eleve", id, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DomainException("ligne défectueuse"));
        var commande = new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [CreationEleve(id)], VersionProtocole: 2);

        await c.Handler.Handle(commande, CancellationToken.None);

        Assert.Empty(c.Uow.Object.EntitesSynchroniseesEnCours);
    }

    // ---- Revalidation de permission par table/action (Point 3.2 de l'audit, lots 1-5, 2026-10-19) ----

    [Fact]
    public async Task TraiterChangementAsync_creation_classe_sans_la_permission_classe_creer_est_refusee()
    {
        // Avant correctif : un compte avec seulement "synchronisation.pousser" (donc tout rôle
        // non-admin) pouvait créer une classe via ce chemin générique sans jamais détenir
        // "classe.creer", alors que POST /api/classes le lui refuserait.
        var enregistrementId = Guid.NewGuid();
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "classe", enregistrementId, "Creation",
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [changement], Permissions: ["synchronisation.pousser"]);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(commande, CancellationToken.None));

        registre.Verify(r => r.ObtenirParIdAsync("classe", It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        changementsServeur.Verify(c => c.Ajouter(It.IsAny<GenieSoft.Domain.Entities.ChangementServeur>()), Times.Never);
    }

    [Fact]
    public async Task TraiterChangementAsync_creation_classe_avec_la_permission_classe_creer_est_acceptee()
    {
        var enregistrementId = Guid.NewGuid();
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("classe", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((EntiteBase?)null);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "classe", enregistrementId, "Creation",
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [changement], Permissions: ["classe.creer"]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Applique", resultats[0].Statut);
        registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Once);
    }

    [Fact]
    public async Task TraiterChangementAsync_modification_matiere_sans_modifier_ni_archiver_est_refusee()
    {
        var enregistrementId = Guid.NewGuid();
        var matiere = new GenieSoft.Domain.Entities.Matiere(Guid.NewGuid(), "Mathématiques");

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("matiere", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(matiere);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "matiere", enregistrementId, "Modification",
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(matiere.EtablissementId, Guid.NewGuid(), [changement], Permissions: ["matiere.creer"]);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(commande, CancellationToken.None));

        changementsServeur.Verify(c => c.Ajouter(It.IsAny<GenieSoft.Domain.Entities.ChangementServeur>()), Times.Never);
    }

    [Fact]
    public async Task TraiterChangementAsync_modification_matiere_avec_seulement_archiver_est_acceptee()
    {
        // "Modifier" et "Archiver" sont deux permissions distinctes côté client, mais la même
        // valeur TypeOperation="Modification" ici ne les distingue pas — n'importe laquelle des
        // deux doit suffire.
        var enregistrementId = Guid.NewGuid();
        var matiere = new GenieSoft.Domain.Entities.Matiere(Guid.NewGuid(), "Mathématiques");

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("matiere", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(matiere);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "matiere", enregistrementId, "Modification",
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(matiere.EtablissementId, Guid.NewGuid(), [changement], Permissions: ["matiere.archiver"]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Fusionne", resultats[0].Statut);
    }

    [Fact]
    public async Task TraiterChangementAsync_modification_classe_avec_seulement_classe_archiver_est_acceptee()
    {
        // Point 7.5 de l'audit (2026-10-19) : Classe a gagné Archiver/Réactiver après ce lot — les
        // deux actions se poussent comme une simple Modification (EstSupprime), tout comme un
        // changement de nom — "classe.archiver" seul doit donc aussi suffire, pas seulement
        // "classe.modifier".
        var enregistrementId = Guid.NewGuid();
        var classe = new GenieSoft.Domain.Entities.Classe(
            Guid.NewGuid(), "6ème A", Guid.NewGuid(), Guid.NewGuid(),
            GenieSoft.Domain.Enums.Cycle.College, GenieSoft.Domain.Enums.TypeEnseignement.General);

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("classe", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(classe);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "classe", enregistrementId, "Modification",
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(classe.EtablissementId, Guid.NewGuid(), [changement], Permissions: ["classe.archiver"]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Fusionne", resultats[0].Statut);
    }

    /// <summary>Point 7.3 de l'audit (2026-10-19) : ArchiverAffectationEnseignantAsync
    /// (retire l'ancien titulaire lors d'un changement) pousse une Modification —
    /// même permission que la création.</summary>
    [Fact]
    public async Task TraiterChangementAsync_modification_affectationenseignant_sans_permission_est_refusee()
    {
        var enregistrementId = Guid.NewGuid();
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "affectationenseignant", enregistrementId, "Modification",
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [changement], Permissions: ["synchronisation.pousser"]);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(commande, CancellationToken.None));

        registre.Verify(r => r.ObtenirParIdAsync("affectationenseignant", It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        changementsServeur.Verify(c => c.Ajouter(It.IsAny<GenieSoft.Domain.Entities.ChangementServeur>()), Times.Never);
    }

    [Fact]
    public async Task TraiterChangementAsync_modification_affectationenseignant_avec_affectation_enseignant_creer_est_acceptee()
    {
        var enregistrementId = Guid.NewGuid();
        var affectation = new GenieSoft.Domain.Entities.AffectationEnseignant(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("affectationenseignant", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(affectation);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "affectationenseignant", enregistrementId, "Modification",
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(affectation.EtablissementId, Guid.NewGuid(), [changement], Permissions: ["affectation_enseignant.creer"]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Fusionne", resultats[0].Statut);
    }

    [Fact]
    public async Task TraiterChangementAsync_une_table_que_le_poste_ne_fait_que_creer_est_refusee_en_modification()
    {
        // Synchronisation fermée par défaut (2026-10-28) : "statuteleve" est créé par le poste, jamais modifié. Jusque-là, sa
        // modification était acceptée de n'importe quel compte, même sans aucune permission ; elle est désormais refusée.
        var enregistrementId = Guid.NewGuid();
        var etablissementId = Guid.NewGuid();
        var statut = new GenieSoft.Domain.Entities.StatutEleve("TEST", "Test", systeme: false, etablissementId);

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var journauxConflit = new Mock<IJournalConflitRepository>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = CreerMockUow();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        registre.Setup(r => r.ObtenirParIdAsync("statuteleve", enregistrementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(statut);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "statuteleve", enregistrementId, "Modification",
            new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, journauxConflit.Object, journalAudit.Object, uow.Object, horloge.Object);
        var commande = new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement], Permissions: []);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(commande, CancellationToken.None));
    }

    /// <summary>RAPPORT.md §147 : une présence poussée par un compte Enseignant est revérifiée contre ses affectations lues sur le serveur.</summary>
    [Theory]
    [InlineData(true, "Fusionne")]
    [InlineData(false, "Rejete")]
    public async Task Handle_revalide_le_perimetre_d_un_enseignant(bool saClasse, string statutAttendu)
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurId = Guid.NewGuid();
        var classeAutorisee = Guid.NewGuid();
        var presence = new GenieSoft.Domain.Entities.Presence(
            etablissementId, Guid.NewGuid(), saClasse ? classeAutorisee : Guid.NewGuid(), DateTime.UtcNow.Date, GenieSoft.Domain.Enums.StatutPresence.Present);
        var fiche = new GenieSoft.Domain.Entities.Enseignant(etablissementId, "Awa", "Diallo", Guid.NewGuid());
        var role = new GenieSoft.Domain.Entities.Role("ENSEIGNANT", "Enseignant", true, null);

        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync("presence", presence.Id, It.IsAny<CancellationToken>())).ReturnsAsync(presence);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var utilisateurRoles = new Mock<IUtilisateurRoleRepository>();
        utilisateurRoles.Setup(r => r.ObtenirParUtilisateurAsync(utilisateurId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new GenieSoft.Domain.Entities.UtilisateurRole(etablissementId, utilisateurId, role.Id, true, null)]);
        var roles = new Mock<IRoleRepository>();
        roles.Setup(r => r.ObtenirParIdAsync(role.Id, It.IsAny<CancellationToken>())).ReturnsAsync(role);
        var enseignants = new Mock<IEnseignantRepository>();
        enseignants.Setup(r => r.ObtenirParUtilisateurAsync(utilisateurId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(fiche);
        var affectations = new Mock<IAffectationEnseignantRepository>();
        affectations.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new GenieSoft.Domain.Entities.AffectationEnseignant(etablissementId, fiche.Id, classeAutorisee, Guid.NewGuid(), Guid.NewGuid())]);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "presence", presence.Id, "Modification",
            new Dictionary<string, JsonElement> { [nameof(GenieSoft.Domain.Entities.Presence.Statut)] = VersJsonElement(1) },
            new Dictionary<string, DateTime> { [nameof(GenieSoft.Domain.Entities.Presence.Statut)] = DateTime.UtcNow });

        var handler = new PousserChangementsHandler(
            registre.Object, new Mock<IChangementServeurRepository>().Object, new Mock<IJournalConflitRepository>().Object,
            new Mock<IJournalAuditRepository>().Object, CreerMockUow().Object, horloge.Object,
            utilisateurRoles: utilisateurRoles.Object, roles: roles.Object, enseignants: enseignants.Object, affectations: affectations.Object);
        var resultats = await handler.Handle(
            new PousserChangementsCommand(etablissementId, Guid.NewGuid(), [changement], VersionProtocole: 2, UtilisateurId: utilisateurId, Permissions: ["presence.modifier"]), CancellationToken.None);

        Assert.Equal(statutAttendu, resultats[0].Statut);
        if (!saClasse) Assert.Equal(GenieSoft.Domain.Regles.PerimetreEnseignant.MessageHorsPerimetre, resultats[0].Motif);
    }

    [Fact]
    public async Task Handle_refuse_une_creation_qui_reprend_l_identifiant_d_une_fiche_d_une_autre_ecole()
    {
        // AUDIT Y1 : la « création » répondait « Applique » puis était journalisée dans l'école de l'appelant, qui recevait la fiche au tirage.
        var enregistrementId = Guid.NewGuid();
        var eleveEtranger = new GenieSoft.Domain.Entities.Eleve(
            Guid.NewGuid(), "NE-ETR-0002", "Autre", "Établissement", new DateTime(2012, 1, 1), Guid.NewGuid());
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync("eleve", enregistrementId, It.IsAny<CancellationToken>())).ReturnsAsync(eleveEtranger);
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);

        var handler = new PousserChangementsHandler(registre.Object, changementsServeur.Object, new Mock<IJournalConflitRepository>().Object,
            new Mock<IJournalAuditRepository>().Object, CreerMockUow().Object, horloge.Object);
        var commande = new PousserChangementsCommand(Guid.NewGuid(), Guid.NewGuid(), [CreationEleve(enregistrementId)], Permissions: ["eleve.creer"]);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));

        changementsServeur.Verify(c => c.Ajouter(It.IsAny<GenieSoft.Domain.Entities.ChangementServeur>()), Times.Never);
    }

    [Fact]
    public void BornerHorodatagesFuturs_ramene_a_l_heure_du_serveur_un_horodatage_trop_en_avance()
    {
        // AUDIT Y3 : un horodatage futur gagnait toutes les fusions suivantes et rendait le champ impossible à corriger.
        var maintenant = new DateTime(2026, 10, 31, 12, 0, 0, DateTimeKind.Utc);
        var changement = new ChangementEntrantDto(Guid.NewGuid(), "eleve", Guid.NewGuid(), "Modification",
            new Dictionary<string, JsonElement> { ["Prenom"] = VersJsonElement("A"), ["Nom"] = VersJsonElement("B") },
            new Dictionary<string, DateTime> { ["Prenom"] = maintenant.AddYears(10), ["Nom"] = maintenant.AddMinutes(2) });

        var borne = PousserChangementsHandler.BornerHorodatagesFuturs(changement, maintenant);

        Assert.Equal(maintenant, borne.HorodatagesChamps["Prenom"]);
        Assert.Equal(maintenant.AddMinutes(2), borne.HorodatagesChamps["Nom"]);
    }

    [Fact]
    public async Task Handle_refuse_un_paiement_a_montant_nul()
    {
        // AUDIT Y7 : la création par réflexion contournait le constructeur.
        var c = new Contexte();
        var commande = new PousserChangementsCommand(
            c.Ecole, Guid.NewGuid(), [CreationPaiement(Guid.NewGuid(), Guid.NewGuid(), 0m, Guid.NewGuid())], VersionProtocole: 2, Permissions: ["paiement.creer"]);

        var resultats = await c.Handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Rejete", resultats[0].Statut);
    }

    [Fact]
    public async Task Handle_refuse_un_paiement_dont_l_auteur_est_d_une_autre_ecole()
    {
        // AUDIT Y8.
        var c = new Contexte();
        var commande = new PousserChangementsCommand(
            Guid.NewGuid(), Guid.NewGuid(), [CreationPaiement(Guid.NewGuid(), Guid.NewGuid(), 15000m, Guid.NewGuid())], VersionProtocole: 2, Permissions: ["paiement.creer"]);

        var resultats = await c.Handler.Handle(commande, CancellationToken.None);

        Assert.Equal("Rejete", resultats[0].Statut);
    }
}
