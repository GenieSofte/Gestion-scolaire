using GenieSoft.Application.AffectationsEnseignants.Commands.CreerAffectationEnseignant;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.AffectationsEnseignants;

public class CreerAffectationEnseignantHandlerTests
{
    private static (Guid etablissementId, Guid enseignantId, Guid classeId, Guid matiereId, Guid anneeScolaireId) NouveauxIdentifiants() =>
        (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    private static (CreerAffectationEnseignantHandler handler, Mock<IAffectationEnseignantRepository> affectations, Mock<IUnitOfWork> uow) CreerHandler(
        Guid etablissementId, Guid enseignantId, Guid classeId, Guid matiereId, Guid anneeScolaireId,
        bool enseignantTrouve = true, bool classeTrouvee = true, bool matiereTrouvee = true, bool anneeScolaireTrouvee = true,
        bool matiereArchivee = false)
    {
        var affectations = new Mock<IAffectationEnseignantRepository>();

        var enseignants = new Mock<IEnseignantRepository>();
        enseignants.Setup(r => r.ObtenirParIdAsync(enseignantId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enseignantTrouve ? new Enseignant(etablissementId, "Amadou", "Ibrahim", Guid.NewGuid()) : null);

        var classes = new Mock<IClasseRepository>();
        classes.Setup(r => r.ObtenirParIdAsync(classeId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(classeTrouvee
                ? new Classe(etablissementId, "6ème A", Guid.NewGuid(), anneeScolaireId, Cycle.College, TypeEnseignement.General)
                : null);

        var matieres = new Mock<IMatiereRepository>();
        Matiere? matiere = matiereTrouvee ? new Matiere(etablissementId, "Mathématiques") : null;
        if (matiere is not null && matiereArchivee) matiere.MarquerSupprime(null, DateTime.UtcNow);
        matieres.Setup(r => r.ObtenirParIdAsync(matiereId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(matiere);

        var anneesScolaires = new Mock<IAnneeScolaireRepository>();
        anneesScolaires.Setup(r => r.ObtenirParIdAsync(anneeScolaireId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(anneeScolaireTrouvee
                ? new AnneeScolaire(etablissementId, "2026-2027", DateTime.UtcNow, DateTime.UtcNow.AddMonths(9))
                : null);

        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerAffectationEnseignantHandler(
            affectations.Object, enseignants.Object, classes.Object, matieres.Object, anneesScolaires.Object, uow.Object);

        return (handler, affectations, uow);
    }

    [Fact]
    public async Task Handle_cree_une_affectation_et_retourne_son_identifiant()
    {
        var (etablissementId, enseignantId, classeId, matiereId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, affectations, uow) = CreerHandler(etablissementId, enseignantId, classeId, matiereId, anneeScolaireId);

        var id = await handler.Handle(
            new CreerAffectationEnseignantCommand(
                etablissementId, enseignantId, classeId, matiereId, anneeScolaireId,
                Coefficient: 3, HeuresParSemaine: 4, ProfesseurPrincipal: false),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        affectations.Verify(r => r.Ajouter(It.IsAny<AffectationEnseignant>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_lenseignant_nappartient_pas_a_letablissement()
    {
        var (etablissementId, enseignantId, classeId, matiereId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, affectations, _) = CreerHandler(etablissementId, enseignantId, classeId, matiereId, anneeScolaireId, enseignantTrouve: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerAffectationEnseignantCommand(etablissementId, enseignantId, classeId, matiereId, anneeScolaireId, null, null, false),
            CancellationToken.None));

        affectations.Verify(r => r.Ajouter(It.IsAny<AffectationEnseignant>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_la_classe_nappartient_pas_a_letablissement()
    {
        var (etablissementId, enseignantId, classeId, matiereId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, affectations, _) = CreerHandler(etablissementId, enseignantId, classeId, matiereId, anneeScolaireId, classeTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerAffectationEnseignantCommand(etablissementId, enseignantId, classeId, matiereId, anneeScolaireId, null, null, false),
            CancellationToken.None));

        affectations.Verify(r => r.Ajouter(It.IsAny<AffectationEnseignant>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_la_matiere_nappartient_pas_a_letablissement()
    {
        var (etablissementId, enseignantId, classeId, matiereId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, affectations, _) = CreerHandler(etablissementId, enseignantId, classeId, matiereId, anneeScolaireId, matiereTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerAffectationEnseignantCommand(etablissementId, enseignantId, classeId, matiereId, anneeScolaireId, null, null, false),
            CancellationToken.None));

        affectations.Verify(r => r.Ajouter(It.IsAny<AffectationEnseignant>()), Times.Never);
    }

    /// <summary>Point 10.1 de l'audit (2026-10-19) : depuis qu'EfMatiereRepository ne filtre
    /// plus "!EstSupprime", une matière archivée reste trouvable — ce handler doit la
    /// rejeter explicitement lui-même, plutôt que de créer une affectation invalide.</summary>
    [Fact]
    public async Task Handle_refuse_une_matiere_archivee()
    {
        var (etablissementId, enseignantId, classeId, matiereId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, affectations, _) = CreerHandler(etablissementId, enseignantId, classeId, matiereId, anneeScolaireId, matiereArchivee: true);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(
            new CreerAffectationEnseignantCommand(etablissementId, enseignantId, classeId, matiereId, anneeScolaireId, null, null, false),
            CancellationToken.None));

        affectations.Verify(r => r.Ajouter(It.IsAny<AffectationEnseignant>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_lannee_scolaire_nappartient_pas_a_letablissement()
    {
        var (etablissementId, enseignantId, classeId, matiereId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, affectations, _) = CreerHandler(etablissementId, enseignantId, classeId, matiereId, anneeScolaireId, anneeScolaireTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerAffectationEnseignantCommand(etablissementId, enseignantId, classeId, matiereId, anneeScolaireId, null, null, false),
            CancellationToken.None));

        affectations.Verify(r => r.Ajouter(It.IsAny<AffectationEnseignant>()), Times.Never);
    }
}
