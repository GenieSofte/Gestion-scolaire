using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Enseignants.Commands.ModifierEnseignant;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Enseignants;

/// <summary>Aucun test n'existait pour ce handler avant le chantier "Email +
/// matières enseignées" (2026-10-04) — couvre en particulier la sémantique
/// MatiereIds null (inchangé) vs liste (remplacement intégral).</summary>
public class ModifierEnseignantHandlerTests
{
    private static Enseignant CreerEnseignant(Guid etablissementId, Guid statutId) =>
        new(etablissementId, "Amadou", "Ibrahim", statutId);

    private static (Mock<IEnseignantRepository> Enseignants, Mock<IStatutEnseignantRepository> Statuts,
        Mock<IMatiereRepository> Matieres, Mock<IEnseignantMatiereRepository> EnseignantsMatieres, Mock<IUnitOfWork> Uow, ModifierEnseignantHandler Handler)
        CreerHandler(Guid etablissementId, Enseignant enseignant, Guid statutId)
    {
        var enseignants = new Mock<IEnseignantRepository>();
        enseignants.Setup(r => r.ObtenirParIdAsync(enseignant.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(enseignant);
        var statuts = new Mock<IStatutEnseignantRepository>();
        statuts.Setup(r => r.ObtenirParIdAsync(statutId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StatutEnseignant("TITULAIRE", "Titulaire", systeme: true, etablissementId: null));
        var matieres = new Mock<IMatiereRepository>();
        var enseignantsMatieres = new Mock<IEnseignantMatiereRepository>();
        enseignantsMatieres.Setup(r => r.ObtenirParEnseignantAsync(enseignant.Id, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierEnseignantHandler(enseignants.Object, statuts.Object, matieres.Object, enseignantsMatieres.Object, horloge.Object, uow.Object);
        return (enseignants, statuts, matieres, enseignantsMatieres, uow, handler);
    }

    [Fact]
    public async Task Handle_met_a_jour_lemail()
    {
        var etablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var enseignant = CreerEnseignant(etablissementId, statutId);
        var (_, _, _, _, _, handler) = CreerHandler(etablissementId, enseignant, statutId);

        await handler.Handle(
            new ModifierEnseignantCommand(etablissementId, enseignant.Id, "Amadou", "Ibrahim", statutId, null, null, null, null, "nouveau@ecole.ne", null),
            CancellationToken.None);

        Assert.Equal("nouveau@ecole.ne", enseignant.Email);
    }

    [Fact]
    public async Task Handle_avec_MatiereIds_null_ne_touche_pas_aux_matieres_existantes()
    {
        var etablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var enseignant = CreerEnseignant(etablissementId, statutId);
        var (_, _, _, enseignantsMatieres, _, handler) = CreerHandler(etablissementId, enseignant, statutId);

        await handler.Handle(
            new ModifierEnseignantCommand(etablissementId, enseignant.Id, "Amadou", "Ibrahim", statutId, null, null, null, null, null, null),
            CancellationToken.None);

        enseignantsMatieres.Verify(em => em.Ajouter(It.IsAny<EnseignantMatiere>()), Times.Never);
        enseignantsMatieres.Verify(em => em.Supprimer(It.IsAny<EnseignantMatiere>()), Times.Never);
    }

    [Fact]
    public async Task Handle_avec_une_liste_de_matieres_remplace_integralement_lensemble_existant()
    {
        var etablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var enseignant = CreerEnseignant(etablissementId, statutId);
        var matiereConservee = new Matiere(etablissementId, "Mathématiques");
        var matiereRetiree = new Matiere(etablissementId, "Physique");
        var matiereAjoutee = new Matiere(etablissementId, "Chimie");

        var enseignants = new Mock<IEnseignantRepository>();
        enseignants.Setup(r => r.ObtenirParIdAsync(enseignant.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(enseignant);
        var statuts = new Mock<IStatutEnseignantRepository>();
        statuts.Setup(r => r.ObtenirParIdAsync(statutId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StatutEnseignant("TITULAIRE", "Titulaire", systeme: true, etablissementId: null));
        var matieres = new Mock<IMatiereRepository>();
        matieres.Setup(m => m.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([matiereConservee, matiereRetiree, matiereAjoutee]);
        var existanteConservee = new EnseignantMatiere(etablissementId, enseignant.Id, matiereConservee.Id);
        var existanteRetiree = new EnseignantMatiere(etablissementId, enseignant.Id, matiereRetiree.Id);
        var enseignantsMatieres = new Mock<IEnseignantMatiereRepository>();
        enseignantsMatieres.Setup(r => r.ObtenirParEnseignantAsync(enseignant.Id, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([existanteConservee, existanteRetiree]);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierEnseignantHandler(enseignants.Object, statuts.Object, matieres.Object, enseignantsMatieres.Object, horloge.Object, uow.Object);

        await handler.Handle(
            new ModifierEnseignantCommand(etablissementId, enseignant.Id, "Amadou", "Ibrahim", statutId, null, null, null, null, null,
                [matiereConservee.Id, matiereAjoutee.Id]),
            CancellationToken.None);

        enseignantsMatieres.Verify(em => em.Supprimer(existanteRetiree), Times.Once);
        enseignantsMatieres.Verify(em => em.Supprimer(existanteConservee), Times.Never);
        enseignantsMatieres.Verify(em => em.Ajouter(It.Is<EnseignantMatiere>(x => x.MatiereId == matiereAjoutee.Id)), Times.Once);
        enseignantsMatieres.Verify(em => em.Ajouter(It.Is<EnseignantMatiere>(x => x.MatiereId == matiereConservee.Id)), Times.Never);
    }

    /// <summary>Point 10.1 de l'audit (2026-10-19) : même raisonnement que
    /// CreerEnseignantHandlerTests — idsConnus doit exclure explicitement les matières
    /// archivées depuis qu'EfMatiereRepository ne les filtre plus.</summary>
    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_une_matiere_est_archivee()
    {
        var etablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var enseignant = CreerEnseignant(etablissementId, statutId);
        var matiereArchivee = new Matiere(etablissementId, "Latin");
        matiereArchivee.MarquerSupprime(null, DateTime.UtcNow);

        var (_, _, matieres, enseignantsMatieres, _, handler) = CreerHandler(etablissementId, enseignant, statutId);
        matieres.Setup(m => m.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([matiereArchivee]);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new ModifierEnseignantCommand(etablissementId, enseignant.Id, "Amadou", "Ibrahim", statutId, null, null, null, null, null,
                [matiereArchivee.Id]),
            CancellationToken.None));

        enseignantsMatieres.Verify(em => em.Ajouter(It.IsAny<EnseignantMatiere>()), Times.Never);
    }

    [Fact]
    public async Task Handle_avec_une_liste_vide_retire_toutes_les_matieres()
    {
        var etablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var enseignant = CreerEnseignant(etablissementId, statutId);
        var matiere = new Matiere(etablissementId, "Mathématiques");
        var existante = new EnseignantMatiere(etablissementId, enseignant.Id, matiere.Id);

        var enseignants = new Mock<IEnseignantRepository>();
        enseignants.Setup(r => r.ObtenirParIdAsync(enseignant.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(enseignant);
        var statuts = new Mock<IStatutEnseignantRepository>();
        statuts.Setup(r => r.ObtenirParIdAsync(statutId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StatutEnseignant("TITULAIRE", "Titulaire", systeme: true, etablissementId: null));
        var matieres = new Mock<IMatiereRepository>();
        var enseignantsMatieres = new Mock<IEnseignantMatiereRepository>();
        enseignantsMatieres.Setup(r => r.ObtenirParEnseignantAsync(enseignant.Id, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([existante]);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierEnseignantHandler(enseignants.Object, statuts.Object, matieres.Object, enseignantsMatieres.Object, horloge.Object, uow.Object);

        await handler.Handle(
            new ModifierEnseignantCommand(etablissementId, enseignant.Id, "Amadou", "Ibrahim", statutId, null, null, null, null, null, []),
            CancellationToken.None);

        enseignantsMatieres.Verify(em => em.Supprimer(existante), Times.Once);
        enseignantsMatieres.Verify(em => em.Ajouter(It.IsAny<EnseignantMatiere>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_lenseignant_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var enseignants = new Mock<IEnseignantRepository>();
        enseignants.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Enseignant?)null);
        var statuts = new Mock<IStatutEnseignantRepository>();
        var matieres = new Mock<IMatiereRepository>();
        var enseignantsMatieres = new Mock<IEnseignantMatiereRepository>();
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierEnseignantHandler(enseignants.Object, statuts.Object, matieres.Object, enseignantsMatieres.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new ModifierEnseignantCommand(etablissementId, Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid(), null, null, null, null, null, null),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_met_a_jour_le_numero_de_carte_d_identite_et_les_annees_d_experience()
    {
        var etablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var enseignant = CreerEnseignant(etablissementId, statutId);
        var (_, _, _, _, _, handler) = CreerHandler(etablissementId, enseignant, statutId);

        await handler.Handle(
            new ModifierEnseignantCommand(etablissementId, enseignant.Id, "Amadou", "Ibrahim", statutId, null, null, null, null, null, null,
                NumeroCarteIdentite: "NE-1234567", AnneesExperience: 12),
            CancellationToken.None);

        Assert.Equal("NE-1234567", enseignant.NumeroCarteIdentite);
        Assert.Equal(12, enseignant.AnneesExperience);
    }
}
