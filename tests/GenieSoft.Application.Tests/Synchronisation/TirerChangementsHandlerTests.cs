using GenieSoft.Application.Synchronisation.Queries.TirerChangements;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using Moq;

namespace GenieSoft.Application.Tests.Synchronisation;

// Note : le callback de ObtenirParIdAsync ci-dessous prend (string, Guid,
// CancellationToken), pas un EntiteBase comme suggéré par le brief — c'est la
// signature réelle de IRegistreEntitesSynchronisables.ObtenirParIdAsync
// (voir src/GenieSoft.Domain/Interfaces/IRegistreEntitesSynchronisables.cs).
public class TirerChangementsHandlerTests
{
    private static ChangementServeur CreerChangement(Guid etablissementId) =>
        new(etablissementId, "eleve", Guid.NewGuid(), "Creation", Guid.NewGuid(), DateTime.UtcNow);

    private static Eleve CreerEleveFactice(Guid etablissementId) =>
        new(etablissementId, $"MAT-{Guid.NewGuid():N}", "Prenom", "Nom", new DateTime(2012, 1, 1), Guid.NewGuid());

    [Fact]
    public async Task Handle_pose_PlusDeChangements_a_vrai_quand_le_repository_renvoie_la_ligne_sentinelle()
    {
        var etablissementId = Guid.NewGuid();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var registre = new Mock<IRegistreEntitesSynchronisables>();

        // 501 éléments = tailleMax (500) + 1 sentinelle.
        var lot = Enumerable.Range(0, 501).Select(_ => CreerChangement(etablissementId)).ToList();
        changementsServeur
            .Setup(r => r.ObtenirDepuisAsync(etablissementId, 0, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(lot);
        registre
            .Setup(r => r.ObtenirParIdAsync("eleve", It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string _, Guid _, CancellationToken _) => CreerEleveFactice(etablissementId));

        var handler = new TirerChangementsHandler(changementsServeur.Object, registre.Object);
        var resultat = await handler.Handle(new TirerChangementsQuery(etablissementId, 0), CancellationToken.None);

        Assert.True(resultat.PlusDeChangements);
        Assert.Equal(500, resultat.Changements.Count);
    }

    [Fact]
    public async Task Handle_pose_PlusDeChangements_a_faux_quand_le_repository_renvoie_moins_que_tailleMax_plus_un()
    {
        var etablissementId = Guid.NewGuid();
        var changementsServeur = new Mock<IChangementServeurRepository>();
        var registre = new Mock<IRegistreEntitesSynchronisables>();

        var lot = Enumerable.Range(0, 10).Select(_ => CreerChangement(etablissementId)).ToList();
        changementsServeur
            .Setup(r => r.ObtenirDepuisAsync(etablissementId, 0, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(lot);
        registre
            .Setup(r => r.ObtenirParIdAsync("eleve", It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string _, Guid _, CancellationToken _) => CreerEleveFactice(etablissementId));

        var handler = new TirerChangementsHandler(changementsServeur.Object, registre.Object);
        var resultat = await handler.Handle(new TirerChangementsQuery(etablissementId, 0), CancellationToken.None);

        Assert.False(resultat.PlusDeChangements);
        Assert.Equal(10, resultat.Changements.Count);
    }

    // Un 3e test visant à vérifier que NouveauCurseur est calculé sur le
    // dernier élément réellement renvoyé (jamais sur la sentinelle) était
    // prévu dans le brief. Il a été retiré : ChangementServeur.NumeroSequence
    // est une colonne IDENTITY, en lecture seule et jamais assignable depuis
    // le constructeur public (confirmé en lisant
    // src/GenieSoft.Domain/Entities/ChangementServeur.cs, commentaire du
    // constructeur). Tous les ChangementServeur construits en mémoire pour un
    // mock ont donc NumeroSequence = 0, y compris le 500e et le 501e (la
    // sentinelle) : un test comparant NouveauCurseur à une valeur attendue ne
    // testerait rien de réel (toujours 0 des deux côtés), et le forcer à
    // "passer" masquerait l'absence de couverture au lieu de la documenter.
    // Le comportement "curseur = NumeroSequence du dernier élément retenu,
    // sentinelle exclue" reste néanmoins couvert indirectement par
    // EfChangementServeurRepositoryTests (base Postgres réelle, IDENTITY
    // effectivement généré) et par le compte tronqué à 500 vérifié dans les
    // deux tests ci-dessus.

    [Fact]
    public async Task Une_table_sensible_ne_descend_que_vers_un_compte_qui_peut_la_lire()
    {
        // RAPPORT.md §144 : un enseignant ne reçoit ni les paiements ni les comptes des autres ; le curseur avance quand même.
        var etablissementId = Guid.NewGuid();
        var moi = Guid.NewGuid();
        var autre = Guid.NewGuid();
        var lot = new List<ChangementServeur>
        {
            new(etablissementId, "paiement", Guid.NewGuid(), "Creation", Guid.NewGuid(), DateTime.UtcNow),
            new(etablissementId, "utilisateur", autre, "Creation", Guid.NewGuid(), DateTime.UtcNow),
            new(etablissementId, "utilisateur", moi, "Creation", Guid.NewGuid(), DateTime.UtcNow),
            CreerChangement(etablissementId),
        };
        var changementsServeur = new Mock<IChangementServeurRepository>();
        changementsServeur.Setup(r => r.ObtenirDepuisAsync(etablissementId, 0, It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(lot);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string _, Guid _, CancellationToken _) => CreerEleveFactice(etablissementId));
        var handler = new TirerChangementsHandler(changementsServeur.Object, registre.Object);

        var enseignant = await handler.Handle(new TirerChangementsQuery(etablissementId, 0, ["note.creer", "eleve.consulter"], moi), CancellationToken.None);
        var administrateur = await handler.Handle(
            new TirerChangementsQuery(etablissementId, 0, ["paiement.consulter", "utilisateur.consulter"], moi), CancellationToken.None);

        Assert.Equal(2, enseignant.Changements.Count); // sa propre ligne utilisateur et l'élève
        Assert.Equal(4, administrateur.Changements.Count);
        Assert.Equal(lot[^1].NumeroSequence, enseignant.NouveauCurseur);
    }

    [Fact]
    public async Task Les_donnees_scolaires_ne_descendent_pas_vers_le_comptable()
    {
        // RAPPORT.md §148 : notes, bulletins, présences et emploi du temps restent hors du poste d'un comptable.
        var etablissementId = Guid.NewGuid();
        var lot = new List<ChangementServeur>
        {
            new(etablissementId, "note", Guid.NewGuid(), "Creation", Guid.NewGuid(), DateTime.UtcNow),
            new(etablissementId, "bulletin", Guid.NewGuid(), "Creation", Guid.NewGuid(), DateTime.UtcNow),
            new(etablissementId, "presence", Guid.NewGuid(), "Creation", Guid.NewGuid(), DateTime.UtcNow),
            new(etablissementId, "creneauedt", Guid.NewGuid(), "Creation", Guid.NewGuid(), DateTime.UtcNow),
            new(etablissementId, "paiement", Guid.NewGuid(), "Creation", Guid.NewGuid(), DateTime.UtcNow),
        };
        var changementsServeur = new Mock<IChangementServeurRepository>();
        changementsServeur.Setup(r => r.ObtenirDepuisAsync(etablissementId, 0, It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(lot);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string _, Guid _, CancellationToken _) => CreerEleveFactice(etablissementId));
        var handler = new TirerChangementsHandler(changementsServeur.Object, registre.Object);

        var comptable = await handler.Handle(
            new TirerChangementsQuery(etablissementId, 0, ["eleve.consulter", "paiement.consulter"], Guid.NewGuid()), CancellationToken.None);

        Assert.Single(comptable.Changements);
        Assert.Equal("paiement", comptable.Changements[0].NomTable);
        Assert.Equal(lot[^1].NumeroSequence, comptable.NouveauCurseur);
    }

    [Fact]
    public async Task La_signature_et_les_photos_ne_descendent_que_vers_qui_peut_les_utiliser()
    {
        // AUDIT Y4.
        var etablissementId = Guid.NewGuid();
        var lot = new List<ChangementServeur>
        {
            new(etablissementId, "visuelofficiel", Guid.NewGuid(), "Creation", Guid.NewGuid(), DateTime.UtcNow),
            new(etablissementId, "photoeleve", Guid.NewGuid(), "Creation", Guid.NewGuid(), DateTime.UtcNow),
        };
        var changementsServeur = new Mock<IChangementServeurRepository>();
        changementsServeur.Setup(r => r.ObtenirDepuisAsync(etablissementId, 0, It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(lot);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string _, Guid _, CancellationToken _) => CreerEleveFactice(etablissementId));
        var handler = new TirerChangementsHandler(changementsServeur.Object, registre.Object);

        var comptable = await handler.Handle(new TirerChangementsQuery(etablissementId, 0, ["paiement.consulter"], Guid.NewGuid()), CancellationToken.None);
        var secretariat = await handler.Handle(
            new TirerChangementsQuery(etablissementId, 0, ["eleve.consulter", "bulletin.consulter"], Guid.NewGuid()), CancellationToken.None);

        Assert.Empty(comptable.Changements);
        Assert.Equal(2, secretariat.Changements.Count);
    }

    [Fact]
    public async Task Le_salaire_prevu_ne_descend_que_vers_qui_consulte_les_depenses()
    {
        // Salaires des enseignants (spec 2026-11-03) : ni l'enseignant ni le secrétariat ne reçoivent les salaires prévus.
        var etablissementId = Guid.NewGuid();
        var lot = new List<ChangementServeur>
        {
            new(etablissementId, "remunerationenseignant", Guid.NewGuid(), "Creation", Guid.NewGuid(), DateTime.UtcNow),
        };
        var changementsServeur = new Mock<IChangementServeurRepository>();
        changementsServeur.Setup(r => r.ObtenirDepuisAsync(etablissementId, 0, It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(lot);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string _, Guid _, CancellationToken _) => CreerEleveFactice(etablissementId));
        var handler = new TirerChangementsHandler(changementsServeur.Object, registre.Object);

        var secretariat = await handler.Handle(
            new TirerChangementsQuery(etablissementId, 0, ["enseignant.consulter", "enseignant.modifier", "paiement.consulter"], Guid.NewGuid()), CancellationToken.None);
        var comptable = await handler.Handle(new TirerChangementsQuery(etablissementId, 0, ["depense.consulter"], Guid.NewGuid()), CancellationToken.None);

        Assert.Empty(secretariat.Changements);
        Assert.Single(comptable.Changements);
    }

    [Fact]
    public async Task Le_numero_de_carte_d_identite_ne_descend_que_vers_qui_peut_creer_ou_modifier_un_enseignant()
    {
        var etablissementId = Guid.NewGuid();
        var enseignant = new Enseignant(etablissementId, "Amadou", "Ibrahim", Guid.NewGuid(), numeroCarteIdentite: "NE-1234567", anneesExperience: 9);
        enseignant.DefinirHorodatagesChamps(new Dictionary<string, DateTime>
        {
            [nameof(Enseignant.Nom)] = DateTime.UtcNow,
            [nameof(Enseignant.NumeroCarteIdentite)] = DateTime.UtcNow,
            [nameof(Enseignant.AnneesExperience)] = DateTime.UtcNow,
        });
        var lot = new List<ChangementServeur> { new(etablissementId, "enseignant", enseignant.Id, "Creation", Guid.NewGuid(), DateTime.UtcNow) };
        var changementsServeur = new Mock<IChangementServeurRepository>();
        changementsServeur.Setup(r => r.ObtenirDepuisAsync(etablissementId, 0, It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(lot);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync("enseignant", enseignant.Id, It.IsAny<CancellationToken>())).ReturnsAsync(enseignant);
        var handler = new TirerChangementsHandler(changementsServeur.Object, registre.Object);

        var lecture = await handler.Handle(new TirerChangementsQuery(etablissementId, 0, ["enseignant.consulter"], Guid.NewGuid()), CancellationToken.None);
        var gestion = await handler.Handle(new TirerChangementsQuery(etablissementId, 0, ["enseignant.consulter", "enseignant.modifier"], Guid.NewGuid()), CancellationToken.None);

        var champsLecture = Assert.Single(lecture.Changements).Champs;
        Assert.DoesNotContain(nameof(Enseignant.NumeroCarteIdentite), champsLecture.Keys);
        Assert.Contains(nameof(Enseignant.AnneesExperience), champsLecture.Keys);
        Assert.Contains(nameof(Enseignant.NumeroCarteIdentite), Assert.Single(gestion.Changements).Champs.Keys);
    }

    [Fact]
    public async Task Le_tampon_de_securite_ne_descend_jamais()
    {
        // AUDIT Y6 : le tampon et les compteurs de verrouillage restent sur le serveur, le reste de la ligne descend.
        var etablissementId = Guid.NewGuid();
        var utilisateur = new Utilisateur(etablissementId, "moi", "hash", "Moi");
        utilisateur.DefinirHorodatagesChamps(new Dictionary<string, DateTime>
        {
            [nameof(Utilisateur.NomComplet)] = DateTime.UtcNow,
            [nameof(Utilisateur.TamponSecurite)] = DateTime.UtcNow,
            [nameof(Utilisateur.TentativesEchec)] = DateTime.UtcNow,
        });
        var lot = new List<ChangementServeur> { new(etablissementId, "utilisateur", utilisateur.Id, "Creation", Guid.NewGuid(), DateTime.UtcNow) };
        var changementsServeur = new Mock<IChangementServeurRepository>();
        changementsServeur.Setup(r => r.ObtenirDepuisAsync(etablissementId, 0, It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(lot);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync("utilisateur", utilisateur.Id, It.IsAny<CancellationToken>())).ReturnsAsync(utilisateur);
        var handler = new TirerChangementsHandler(changementsServeur.Object, registre.Object);

        var resultat = await handler.Handle(new TirerChangementsQuery(etablissementId, 0, ["utilisateur.consulter"], utilisateur.Id), CancellationToken.None);

        var champs = Assert.Single(resultat.Changements).Champs;
        Assert.Contains(nameof(Utilisateur.NomComplet), champs.Keys);
        Assert.DoesNotContain(nameof(Utilisateur.TamponSecurite), champs.Keys);
        Assert.DoesNotContain(nameof(Utilisateur.TentativesEchec), champs.Keys);
    }

    [Fact]
    public async Task Un_enseignant_ne_recoit_que_les_evaluations_de_ses_classes()
    {
        // AUDIT Y5 : même périmètre qu'au push.
        var etablissementId = Guid.NewGuid();
        var utilisateurId = Guid.NewGuid();
        var maClasse = Guid.NewGuid();
        var matiere = Guid.NewGuid();
        var role = new Role(PerimetreEnseignant.CodeRole, "Enseignant", true, null);
        var fiche = new Enseignant(etablissementId, "Amadou", "Ibrahim", Guid.NewGuid());
        var affectation = new AffectationEnseignant(etablissementId, fiche.Id, maClasse, matiere, Guid.NewGuid());
        var chezMoi = new Evaluation(etablissementId, Guid.NewGuid(), maClasse, matiere, fiche.Id, Guid.NewGuid(), "Devoir 1", DateTime.UtcNow);
        var ailleurs = new Evaluation(etablissementId, Guid.NewGuid(), Guid.NewGuid(), matiere, Guid.NewGuid(), Guid.NewGuid(), "Devoir 2", DateTime.UtcNow);

        var lot = new List<ChangementServeur>
        {
            new(etablissementId, "evaluation", chezMoi.Id, "Creation", Guid.NewGuid(), DateTime.UtcNow),
            new(etablissementId, "evaluation", ailleurs.Id, "Creation", Guid.NewGuid(), DateTime.UtcNow),
        };
        var changementsServeur = new Mock<IChangementServeurRepository>();
        changementsServeur.Setup(r => r.ObtenirDepuisAsync(etablissementId, 0, It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(lot);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync("evaluation", chezMoi.Id, It.IsAny<CancellationToken>())).ReturnsAsync(chezMoi);
        registre.Setup(r => r.ObtenirParIdAsync("evaluation", ailleurs.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ailleurs);
        var utilisateurRoles = new Mock<IUtilisateurRoleRepository>();
        utilisateurRoles.Setup(r => r.ObtenirParUtilisateurAsync(utilisateurId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new UtilisateurRole(etablissementId, utilisateurId, role.Id, true, null)]);
        var roles = new Mock<IRoleRepository>();
        roles.Setup(r => r.ObtenirParIdAsync(role.Id, It.IsAny<CancellationToken>())).ReturnsAsync(role);
        var enseignants = new Mock<IEnseignantRepository>();
        enseignants.Setup(r => r.ObtenirParUtilisateurAsync(utilisateurId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(fiche);
        var affectations = new Mock<IAffectationEnseignantRepository>();
        affectations.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync([affectation]);
        var handler = new TirerChangementsHandler(
            changementsServeur.Object, registre.Object, utilisateurRoles.Object, roles.Object, enseignants.Object, affectations.Object);

        var resultat = await handler.Handle(new TirerChangementsQuery(etablissementId, 0, ["evaluation.consulter"], utilisateurId), CancellationToken.None);

        Assert.Equal(chezMoi.Id, Assert.Single(resultat.Changements).EnregistrementId);
        Assert.Equal(lot[^1].NumeroSequence, resultat.NouveauCurseur);
    }
}
