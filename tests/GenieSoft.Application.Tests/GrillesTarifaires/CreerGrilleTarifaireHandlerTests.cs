using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.GrillesTarifaires.Commands.CreerGrilleTarifaire;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.GrillesTarifaires;

public class CreerGrilleTarifaireHandlerTests
{
    private static TypeFrais TypeFraisSysteme() => new("Scolarité", "SCOL", obligatoire: true, recurrent: true, montantDefaut: null, systeme: true, etablissementId: null);
    private static PeriodeFrais PeriodeFraisSysteme() => new("ANNUEL", "Annuel", systeme: true, etablissementId: null);

    [Fact]
    public async Task Handle_cree_une_grille_tarifaire_valide()
    {
        var etablissementId = Guid.NewGuid();
        var typeFrais = TypeFraisSysteme();
        var periodeFrais = PeriodeFraisSysteme();

        var grilles = new Mock<IGrilleTarifaireRepository>();
        grilles.Setup(g => g.ObtenirParCombinaisonAsync(etablissementId, typeFrais.Id, periodeFrais.Id, Secteur.Public, TypeEnseignement.General, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((GrilleTarifaire?)null);

        var typesFrais = new Mock<ITypeFraisRepository>();
        typesFrais.Setup(r => r.ObtenirParIdAsync(typeFrais.Id, It.IsAny<CancellationToken>())).ReturnsAsync(typeFrais);

        var periodesFrais = new Mock<IPeriodeFraisRepository>();
        periodesFrais.Setup(r => r.ObtenirParIdAsync(periodeFrais.Id, It.IsAny<CancellationToken>())).ReturnsAsync(periodeFrais);

        var niveauxClasses = new Mock<INiveauClasseRepository>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerGrilleTarifaireHandler(grilles.Object, typesFrais.Object, periodesFrais.Object, niveauxClasses.Object, uow.Object);

        var id = await handler.Handle(
            new CreerGrilleTarifaireCommand(etablissementId, typeFrais.Id, periodeFrais.Id, Secteur.Public, TypeEnseignement.General, 25000m),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        grilles.Verify(g => g.Ajouter(It.IsAny<GrilleTarifaire>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>RAPPORT.md §74 : un niveau de classe valide (existant, de l'établissement) est
    /// accepté et transmis à l'entité créée.</summary>
    [Fact]
    public async Task Handle_cree_une_grille_tarifaire_specifique_a_un_niveau_valide()
    {
        var etablissementId = Guid.NewGuid();
        var typeFrais = TypeFraisSysteme();
        var periodeFrais = PeriodeFraisSysteme();
        var niveauClasse = new NiveauClasse(etablissementId, "Terminale", Cycle.Lycee);

        var grilles = new Mock<IGrilleTarifaireRepository>();
        grilles.Setup(g => g.ObtenirParCombinaisonAsync(etablissementId, typeFrais.Id, periodeFrais.Id, Secteur.Public, TypeEnseignement.General, niveauClasse.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((GrilleTarifaire?)null);

        var typesFrais = new Mock<ITypeFraisRepository>();
        typesFrais.Setup(r => r.ObtenirParIdAsync(typeFrais.Id, It.IsAny<CancellationToken>())).ReturnsAsync(typeFrais);

        var periodesFrais = new Mock<IPeriodeFraisRepository>();
        periodesFrais.Setup(r => r.ObtenirParIdAsync(periodeFrais.Id, It.IsAny<CancellationToken>())).ReturnsAsync(periodeFrais);

        var niveauxClasses = new Mock<INiveauClasseRepository>();
        niveauxClasses.Setup(r => r.ObtenirParIdAsync(niveauClasse.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(niveauClasse);

        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerGrilleTarifaireHandler(grilles.Object, typesFrais.Object, periodesFrais.Object, niveauxClasses.Object, uow.Object);

        var id = await handler.Handle(
            new CreerGrilleTarifaireCommand(etablissementId, typeFrais.Id, periodeFrais.Id, Secteur.Public, TypeEnseignement.General, 25000m, niveauClasse.Id),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        grilles.Verify(g => g.Ajouter(It.Is<GrilleTarifaire>(gr => gr.NiveauClasseId == niveauClasse.Id)), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_niveau_de_classe_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var typeFrais = TypeFraisSysteme();
        var periodeFrais = PeriodeFraisSysteme();

        var grilles = new Mock<IGrilleTarifaireRepository>();
        var typesFrais = new Mock<ITypeFraisRepository>();
        typesFrais.Setup(r => r.ObtenirParIdAsync(typeFrais.Id, It.IsAny<CancellationToken>())).ReturnsAsync(typeFrais);
        var periodesFrais = new Mock<IPeriodeFraisRepository>();
        periodesFrais.Setup(r => r.ObtenirParIdAsync(periodeFrais.Id, It.IsAny<CancellationToken>())).ReturnsAsync(periodeFrais);
        var niveauxClasses = new Mock<INiveauClasseRepository>();
        niveauxClasses.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((NiveauClasse?)null);

        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerGrilleTarifaireHandler(grilles.Object, typesFrais.Object, periodesFrais.Object, niveauxClasses.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerGrilleTarifaireCommand(etablissementId, typeFrais.Id, periodeFrais.Id, Secteur.Public, TypeEnseignement.General, 25000m, Guid.NewGuid()),
            CancellationToken.None));

        grilles.Verify(g => g.Ajouter(It.IsAny<GrilleTarifaire>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_GrilleTarifaireDejaExistanteException_si_la_combinaison_existe_deja()
    {
        var etablissementId = Guid.NewGuid();
        var typeFrais = TypeFraisSysteme();
        var periodeFrais = PeriodeFraisSysteme();
        var existante = new GrilleTarifaire(etablissementId, typeFrais.Id, periodeFrais.Id, Secteur.Public, TypeEnseignement.General, 25000m);

        var grilles = new Mock<IGrilleTarifaireRepository>();
        grilles.Setup(g => g.ObtenirParCombinaisonAsync(etablissementId, typeFrais.Id, periodeFrais.Id, Secteur.Public, TypeEnseignement.General, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existante);

        var typesFrais = new Mock<ITypeFraisRepository>();
        typesFrais.Setup(r => r.ObtenirParIdAsync(typeFrais.Id, It.IsAny<CancellationToken>())).ReturnsAsync(typeFrais);

        var periodesFrais = new Mock<IPeriodeFraisRepository>();
        periodesFrais.Setup(r => r.ObtenirParIdAsync(periodeFrais.Id, It.IsAny<CancellationToken>())).ReturnsAsync(periodeFrais);

        var uow = new Mock<IUnitOfWork>();
        var niveauxClasses = new Mock<INiveauClasseRepository>();
        var handler = new CreerGrilleTarifaireHandler(grilles.Object, typesFrais.Object, periodesFrais.Object, niveauxClasses.Object, uow.Object);

        await Assert.ThrowsAsync<GrilleTarifaireDejaExistanteException>(() => handler.Handle(
            new CreerGrilleTarifaireCommand(etablissementId, typeFrais.Id, periodeFrais.Id, Secteur.Public, TypeEnseignement.General, 25000m),
            CancellationToken.None));

        grilles.Verify(g => g.Ajouter(It.IsAny<GrilleTarifaire>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_type_de_frais_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var periodeFrais = PeriodeFraisSysteme();

        var grilles = new Mock<IGrilleTarifaireRepository>();
        var typesFrais = new Mock<ITypeFraisRepository>();
        typesFrais.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((TypeFrais?)null);
        var periodesFrais = new Mock<IPeriodeFraisRepository>();
        periodesFrais.Setup(r => r.ObtenirParIdAsync(periodeFrais.Id, It.IsAny<CancellationToken>())).ReturnsAsync(periodeFrais);

        var uow = new Mock<IUnitOfWork>();
        var niveauxClasses = new Mock<INiveauClasseRepository>();
        var handler = new CreerGrilleTarifaireHandler(grilles.Object, typesFrais.Object, periodesFrais.Object, niveauxClasses.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerGrilleTarifaireCommand(etablissementId, Guid.NewGuid(), periodeFrais.Id, Secteur.Public, TypeEnseignement.General, 25000m),
            CancellationToken.None));

        grilles.Verify(g => g.Ajouter(It.IsAny<GrilleTarifaire>()), Times.Never);
    }

    /// <summary>Audit équipe pluridisciplinaire dédié à "Assigner des frais" (RAPPORT.md) : un
    /// type/une période archivé ne doit plus pouvoir être utilisé pour créer une nouvelle grille
    /// tarifaire.</summary>
    [Fact]
    public async Task Handle_refuse_un_type_de_frais_archive()
    {
        var etablissementId = Guid.NewGuid();
        var typeFrais = new TypeFrais("Cantine", null, false, false, null, false, etablissementId);
        typeFrais.MarquerSupprime(null, DateTime.UtcNow);
        var periodeFrais = PeriodeFraisSysteme();

        var grilles = new Mock<IGrilleTarifaireRepository>();
        var typesFrais = new Mock<ITypeFraisRepository>();
        typesFrais.Setup(r => r.ObtenirParIdAsync(typeFrais.Id, It.IsAny<CancellationToken>())).ReturnsAsync(typeFrais);
        var periodesFrais = new Mock<IPeriodeFraisRepository>();
        periodesFrais.Setup(r => r.ObtenirParIdAsync(periodeFrais.Id, It.IsAny<CancellationToken>())).ReturnsAsync(periodeFrais);

        var uow = new Mock<IUnitOfWork>();
        var niveauxClasses = new Mock<INiveauClasseRepository>();
        var handler = new CreerGrilleTarifaireHandler(grilles.Object, typesFrais.Object, periodesFrais.Object, niveauxClasses.Object, uow.Object);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(
            new CreerGrilleTarifaireCommand(etablissementId, typeFrais.Id, periodeFrais.Id, Secteur.Public, TypeEnseignement.General, 25000m),
            CancellationToken.None));

        grilles.Verify(g => g.Ajouter(It.IsAny<GrilleTarifaire>()), Times.Never);
    }
}
