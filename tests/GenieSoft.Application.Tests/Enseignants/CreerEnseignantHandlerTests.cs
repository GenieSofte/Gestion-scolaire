using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Enseignants.Commands.CreerEnseignant;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Enseignants;

public class CreerEnseignantHandlerTests
{
    private static CreerEnseignantHandler CreerHandler(
        Mock<IEnseignantRepository> repo, Mock<IStatutEnseignantRepository> statutsEnseignants,
        Mock<IMatiereRepository>? matieres = null, Mock<IEnseignantMatiereRepository>? enseignantsMatieres = null, Mock<IUnitOfWork>? uow = null) =>
        new(repo.Object, statutsEnseignants.Object,
            (matieres ?? new Mock<IMatiereRepository>()).Object,
            (enseignantsMatieres ?? new Mock<IEnseignantMatiereRepository>()).Object,
            (uow ?? new Mock<IUnitOfWork>()).Object);

    [Fact]
    public async Task Handle_cree_un_enseignant_avec_un_statut_systeme()
    {
        var etablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var repo = new Mock<IEnseignantRepository>();
        var statutsEnseignants = new Mock<IStatutEnseignantRepository>();
        statutsEnseignants.Setup(r => r.ObtenirParIdAsync(statutId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StatutEnseignant("TITULAIRE", "Titulaire", systeme: true, etablissementId: null));
        var uow = new Mock<IUnitOfWork>();
        var handler = CreerHandler(repo, statutsEnseignants, uow: uow);

        var id = await handler.Handle(
            new CreerEnseignantCommand(etablissementId, "Amadou", "Ibrahim", statutId, "ENS-001", "M", "90000000", "CAPES", "Mathématiques", "amadou.ibrahim@ecole.ne", null),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        repo.Verify(r => r.Ajouter(It.Is<Enseignant>(e => e.Email == "amadou.ibrahim@ecole.ne")), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_statut_enseignant_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var repo = new Mock<IEnseignantRepository>();
        var statutsEnseignants = new Mock<IStatutEnseignantRepository>();
        statutsEnseignants.Setup(r => r.ObtenirParIdAsync(statutId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StatutEnseignant?)null);
        var handler = CreerHandler(repo, statutsEnseignants);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerEnseignantCommand(etablissementId, "Amadou", "Ibrahim", statutId, null, null, null, null, null, null, null),
            CancellationToken.None));

        repo.Verify(r => r.Ajouter(It.IsAny<Enseignant>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_statut_enseignant_appartient_a_un_autre_etablissement()
    {
        var etablissementId = Guid.NewGuid();
        var autreEtablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var repo = new Mock<IEnseignantRepository>();
        var statutsEnseignants = new Mock<IStatutEnseignantRepository>();
        statutsEnseignants.Setup(r => r.ObtenirParIdAsync(statutId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StatutEnseignant("LOCAL", "Statut local", systeme: false, etablissementId: autreEtablissementId));
        var handler = CreerHandler(repo, statutsEnseignants);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerEnseignantCommand(etablissementId, "Amadou", "Ibrahim", statutId, null, null, null, null, null, null, null),
            CancellationToken.None));

        repo.Verify(r => r.Ajouter(It.IsAny<Enseignant>()), Times.Never);
    }

    [Fact]
    public async Task Handle_affecte_les_matieres_demandees_quand_elles_appartiennent_a_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var matiere1 = new Matiere(etablissementId, "Mathématiques");
        var matiere2 = new Matiere(etablissementId, "Physique");
        var repo = new Mock<IEnseignantRepository>();
        var statutsEnseignants = new Mock<IStatutEnseignantRepository>();
        statutsEnseignants.Setup(r => r.ObtenirParIdAsync(statutId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StatutEnseignant("TITULAIRE", "Titulaire", systeme: true, etablissementId: null));
        var matieres = new Mock<IMatiereRepository>();
        matieres.Setup(m => m.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([matiere1, matiere2]);
        var enseignantsMatieres = new Mock<IEnseignantMatiereRepository>();
        var handler = CreerHandler(repo, statutsEnseignants, matieres, enseignantsMatieres);

        await handler.Handle(
            new CreerEnseignantCommand(etablissementId, "Amadou", "Ibrahim", statutId, null, null, null, null, null, null,
                [matiere1.Id, matiere2.Id]),
            CancellationToken.None);

        enseignantsMatieres.Verify(em => em.Ajouter(It.Is<EnseignantMatiere>(x => x.MatiereId == matiere1.Id)), Times.Once);
        enseignantsMatieres.Verify(em => em.Ajouter(It.Is<EnseignantMatiere>(x => x.MatiereId == matiere2.Id)), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_une_matiere_nappartient_pas_a_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var repo = new Mock<IEnseignantRepository>();
        var statutsEnseignants = new Mock<IStatutEnseignantRepository>();
        statutsEnseignants.Setup(r => r.ObtenirParIdAsync(statutId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StatutEnseignant("TITULAIRE", "Titulaire", systeme: true, etablissementId: null));
        var matieres = new Mock<IMatiereRepository>();
        matieres.Setup(m => m.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        var handler = CreerHandler(repo, statutsEnseignants, matieres);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerEnseignantCommand(etablissementId, "Amadou", "Ibrahim", statutId, null, null, null, null, null, null,
                [Guid.NewGuid()]),
            CancellationToken.None));

        repo.Verify(r => r.Ajouter(It.IsAny<Enseignant>()), Times.Never);
    }

    /// <summary>Point 10.1 de l'audit (2026-10-19) : depuis qu'EfMatiereRepository ne filtre
    /// plus "!EstSupprime", ObtenirToutesAsync renvoie désormais aussi les matières
    /// archivées — idsConnus doit continuer à les exclure explicitement, sinon une
    /// matière archivée redeviendrait assignable à un nouvel enseignant.</summary>
    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_une_matiere_est_archivee()
    {
        var etablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var matiereArchivee = new Matiere(etablissementId, "Latin");
        matiereArchivee.MarquerSupprime(null, DateTime.UtcNow);
        var repo = new Mock<IEnseignantRepository>();
        var statutsEnseignants = new Mock<IStatutEnseignantRepository>();
        statutsEnseignants.Setup(r => r.ObtenirParIdAsync(statutId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StatutEnseignant("TITULAIRE", "Titulaire", systeme: true, etablissementId: null));
        var matieres = new Mock<IMatiereRepository>();
        matieres.Setup(m => m.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([matiereArchivee]);
        var handler = CreerHandler(repo, statutsEnseignants, matieres);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerEnseignantCommand(etablissementId, "Amadou", "Ibrahim", statutId, null, null, null, null, null, null,
                [matiereArchivee.Id]),
            CancellationToken.None));

        repo.Verify(r => r.Ajouter(It.IsAny<Enseignant>()), Times.Never);
    }

    [Fact]
    public async Task Handle_enregistre_le_numero_de_carte_d_identite_et_les_annees_d_experience()
    {
        var etablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var repo = new Mock<IEnseignantRepository>();
        var statutsEnseignants = new Mock<IStatutEnseignantRepository>();
        statutsEnseignants.Setup(r => r.ObtenirParIdAsync(statutId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StatutEnseignant("TITULAIRE", "Titulaire", systeme: true, etablissementId: null));
        var handler = CreerHandler(repo, statutsEnseignants, uow: new Mock<IUnitOfWork>());

        await handler.Handle(
            new CreerEnseignantCommand(etablissementId, "Amadou", "Ibrahim", statutId, null, null, null, null, null, null, null,
                NumeroCarteIdentite: "NE-1234567", AnneesExperience: 5),
            CancellationToken.None);

        repo.Verify(r => r.Ajouter(It.Is<Enseignant>(e => e.NumeroCarteIdentite == "NE-1234567" && e.AnneesExperience == 5)), Times.Once);
    }
}
