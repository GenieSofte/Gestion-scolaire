using GenieSoft.Application.GrillesTarifaires.Queries.ResoudreMontantGrilleTarifaire;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.GrillesTarifaires;

/// <summary>RAPPORT.md §74 : résolution du montant suggéré pour l'assignation de frais —
/// priorité à la grille spécifique au niveau de la classe de l'élève, repli sur la grille
/// générique (niveau=null) de la même combinaison secteur × type d'enseignement.</summary>
public class ResoudreMontantGrilleTarifaireHandlerTests
{
    [Fact]
    public async Task Handle_renvoie_le_montant_de_la_grille_specifique_au_niveau_si_elle_existe()
    {
        var etablissementId = Guid.NewGuid();
        var typeFraisId = Guid.NewGuid();
        var periodeFraisId = Guid.NewGuid();
        var niveauClasseId = Guid.NewGuid();
        var classe = new Classe(etablissementId, "Terminale A", niveauClasseId, Guid.NewGuid(), Cycle.Lycee, TypeEnseignement.General);
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Prive);
        var grilleSpecifique = new GrilleTarifaire(etablissementId, typeFraisId, periodeFraisId, Secteur.Prive, TypeEnseignement.General, 150000m, niveauClasseId);

        var classes = new Mock<IClasseRepository>();
        classes.Setup(c => c.ObtenirParIdAsync(classe.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(classe);

        var etablissements = new Mock<IEtablissementRepository>();
        etablissements.Setup(e => e.ObtenirParIdAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);

        var grilles = new Mock<IGrilleTarifaireRepository>();
        grilles.Setup(g => g.ObtenirParCombinaisonAsync(etablissementId, typeFraisId, periodeFraisId, Secteur.Prive, TypeEnseignement.General, niveauClasseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(grilleSpecifique);

        var handler = new ResoudreMontantGrilleTarifaireHandler(grilles.Object, classes.Object, etablissements.Object);

        var resultat = await handler.Handle(new ResoudreMontantGrilleTarifaireQuery(etablissementId, typeFraisId, periodeFraisId, classe.Id), CancellationToken.None);

        Assert.Equal(150000m, resultat);
        grilles.Verify(g => g.ObtenirParCombinaisonAsync(etablissementId, typeFraisId, periodeFraisId, Secteur.Prive, TypeEnseignement.General, null, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_replie_sur_la_grille_generique_si_aucune_specifique_au_niveau()
    {
        var etablissementId = Guid.NewGuid();
        var typeFraisId = Guid.NewGuid();
        var periodeFraisId = Guid.NewGuid();
        var niveauClasseId = Guid.NewGuid();
        var classe = new Classe(etablissementId, "6ème A", niveauClasseId, Guid.NewGuid(), Cycle.College, TypeEnseignement.General);
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Public);
        var grilleGenerique = new GrilleTarifaire(etablissementId, typeFraisId, periodeFraisId, Secteur.Public, TypeEnseignement.General, 50000m);

        var classes = new Mock<IClasseRepository>();
        classes.Setup(c => c.ObtenirParIdAsync(classe.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(classe);

        var etablissements = new Mock<IEtablissementRepository>();
        etablissements.Setup(e => e.ObtenirParIdAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);

        var grilles = new Mock<IGrilleTarifaireRepository>();
        grilles.Setup(g => g.ObtenirParCombinaisonAsync(etablissementId, typeFraisId, periodeFraisId, Secteur.Public, TypeEnseignement.General, niveauClasseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((GrilleTarifaire?)null);
        grilles.Setup(g => g.ObtenirParCombinaisonAsync(etablissementId, typeFraisId, periodeFraisId, Secteur.Public, TypeEnseignement.General, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(grilleGenerique);

        var handler = new ResoudreMontantGrilleTarifaireHandler(grilles.Object, classes.Object, etablissements.Object);

        var resultat = await handler.Handle(new ResoudreMontantGrilleTarifaireQuery(etablissementId, typeFraisId, periodeFraisId, classe.Id), CancellationToken.None);

        Assert.Equal(50000m, resultat);
    }

    [Fact]
    public async Task Handle_renvoie_null_si_la_classe_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();

        var classes = new Mock<IClasseRepository>();
        classes.Setup(c => c.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Classe?)null);

        var etablissements = new Mock<IEtablissementRepository>();
        var grilles = new Mock<IGrilleTarifaireRepository>();
        var handler = new ResoudreMontantGrilleTarifaireHandler(grilles.Object, classes.Object, etablissements.Object);

        var resultat = await handler.Handle(
            new ResoudreMontantGrilleTarifaireQuery(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

        Assert.Null(resultat);
        grilles.Verify(g => g.ObtenirParCombinaisonAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Secteur>(), It.IsAny<TypeEnseignement>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_renvoie_null_si_aucune_grille_ne_correspond()
    {
        var etablissementId = Guid.NewGuid();
        var typeFraisId = Guid.NewGuid();
        var periodeFraisId = Guid.NewGuid();
        var niveauClasseId = Guid.NewGuid();
        var classe = new Classe(etablissementId, "5ème B", niveauClasseId, Guid.NewGuid(), Cycle.College, TypeEnseignement.Professionnel);
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Prive);

        var classes = new Mock<IClasseRepository>();
        classes.Setup(c => c.ObtenirParIdAsync(classe.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(classe);

        var etablissements = new Mock<IEtablissementRepository>();
        etablissements.Setup(e => e.ObtenirParIdAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);

        var grilles = new Mock<IGrilleTarifaireRepository>();
        grilles.Setup(g => g.ObtenirParCombinaisonAsync(
                It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Secteur>(), It.IsAny<TypeEnseignement>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GrilleTarifaire?)null);

        var handler = new ResoudreMontantGrilleTarifaireHandler(grilles.Object, classes.Object, etablissements.Object);

        var resultat = await handler.Handle(new ResoudreMontantGrilleTarifaireQuery(etablissementId, typeFraisId, periodeFraisId, classe.Id), CancellationToken.None);

        Assert.Null(resultat);
    }
}
