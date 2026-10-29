using GenieSoft.Application.Synchronisation.Queries.TirerChangements;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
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
}
