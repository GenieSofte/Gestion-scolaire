using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Stages.Commands.CreerStage;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Stages;

public class CreerStageHandlerTests
{
    private static (Guid etablissementId, Guid eleveId, Guid classeId, Guid anneeScolaireId, Guid enseignantId) NouveauxIdentifiants() =>
        (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    private static (CreerStageHandler handler, Mock<IStageRepository> stages, Mock<IUnitOfWork> uow) CreerHandler(
        Guid etablissementId, Guid eleveId, Guid classeId, Guid anneeScolaireId, Guid enseignantId,
        bool eleveTrouve = true, bool classeTrouvee = true, TypeEnseignement typeEnseignement = TypeEnseignement.Professionnel,
        bool enseignantTrouve = true, bool anneeScolaireTrouvee = true)
    {
        var stages = new Mock<IStageRepository>();

        var eleves = new Mock<IEleveRepository>();
        eleves.Setup(r => r.ObtenirParIdAsync(eleveId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(eleveTrouve ? new Eleve(etablissementId, "M-0001", "Awa", "Kader", new DateTime(2008, 1, 1), Guid.NewGuid()) : null);

        var classes = new Mock<IClasseRepository>();
        classes.Setup(r => r.ObtenirParIdAsync(classeId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(classeTrouvee ? new Classe(etablissementId, "TCO 3", Guid.NewGuid(), anneeScolaireId, Cycle.Lycee, typeEnseignement) : null);

        var enseignants = new Mock<IEnseignantRepository>();
        enseignants.Setup(r => r.ObtenirParIdAsync(enseignantId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enseignantTrouve ? new Enseignant(etablissementId, "Amadou", "Ibrahim", Guid.NewGuid()) : null);

        var anneesScolaires = new Mock<IAnneeScolaireRepository>();
        anneesScolaires.Setup(r => r.ObtenirParIdAsync(anneeScolaireId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(anneeScolaireTrouvee ? new AnneeScolaire(etablissementId, "2026-2027", DateTime.UtcNow, DateTime.UtcNow.AddMonths(9)) : null);

        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerStageHandler(stages.Object, eleves.Object, classes.Object, enseignants.Object, anneesScolaires.Object, uow.Object);

        return (handler, stages, uow);
    }

    private static CreerStageCommand Commande(Guid etablissementId, Guid eleveId, Guid classeId, Guid anneeScolaireId, Guid enseignantId) => new(
        etablissementId, eleveId, classeId, anneeScolaireId,
        "Atelier Diallo & Fils", "Niamey", "Maintenance de systèmes automatisés", enseignantId,
        "Issoufou Boubacar", "+227 90 00 00 00", "issoufou@atelier-diallo.ne",
        new DateTime(2026, 3, 1), new DateTime(2026, 3, 29));

    [Fact]
    public async Task Handle_cree_un_stage_et_retourne_son_identifiant()
    {
        var (etablissementId, eleveId, classeId, anneeScolaireId, enseignantId) = NouveauxIdentifiants();
        var (handler, stages, uow) = CreerHandler(etablissementId, eleveId, classeId, anneeScolaireId, enseignantId);

        var id = await handler.Handle(Commande(etablissementId, eleveId, classeId, anneeScolaireId, enseignantId), CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        stages.Verify(r => r.Ajouter(It.Is<Stage>(s => s.Id == id && s.NomEntreprise == "Atelier Diallo & Fils")), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_leleve_nappartient_pas_a_letablissement()
    {
        var (etablissementId, eleveId, classeId, anneeScolaireId, enseignantId) = NouveauxIdentifiants();
        var (handler, stages, _) = CreerHandler(etablissementId, eleveId, classeId, anneeScolaireId, enseignantId, eleveTrouve: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(Commande(etablissementId, eleveId, classeId, anneeScolaireId, enseignantId), CancellationToken.None));

        stages.Verify(r => r.Ajouter(It.IsAny<Stage>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_la_classe_nappartient_pas_a_letablissement()
    {
        var (etablissementId, eleveId, classeId, anneeScolaireId, enseignantId) = NouveauxIdentifiants();
        var (handler, stages, _) = CreerHandler(etablissementId, eleveId, classeId, anneeScolaireId, enseignantId, classeTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(Commande(etablissementId, eleveId, classeId, anneeScolaireId, enseignantId), CancellationToken.None));

        stages.Verify(r => r.Ajouter(It.IsAny<Stage>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_DomainException_si_la_classe_nest_pas_de_la_filiere_professionnelle()
    {
        var (etablissementId, eleveId, classeId, anneeScolaireId, enseignantId) = NouveauxIdentifiants();
        var (handler, stages, uow) = CreerHandler(etablissementId, eleveId, classeId, anneeScolaireId, enseignantId, typeEnseignement: TypeEnseignement.General);

        await Assert.ThrowsAsync<DomainException>(() =>
            handler.Handle(Commande(etablissementId, eleveId, classeId, anneeScolaireId, enseignantId), CancellationToken.None));

        stages.Verify(r => r.Ajouter(It.IsAny<Stage>()), Times.Never);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_tuteur_pedagogique_nappartient_pas_a_letablissement()
    {
        var (etablissementId, eleveId, classeId, anneeScolaireId, enseignantId) = NouveauxIdentifiants();
        var (handler, stages, _) = CreerHandler(etablissementId, eleveId, classeId, anneeScolaireId, enseignantId, enseignantTrouve: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(Commande(etablissementId, eleveId, classeId, anneeScolaireId, enseignantId), CancellationToken.None));

        stages.Verify(r => r.Ajouter(It.IsAny<Stage>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_lannee_scolaire_nappartient_pas_a_letablissement()
    {
        var (etablissementId, eleveId, classeId, anneeScolaireId, enseignantId) = NouveauxIdentifiants();
        var (handler, stages, _) = CreerHandler(etablissementId, eleveId, classeId, anneeScolaireId, enseignantId, anneeScolaireTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(Commande(etablissementId, eleveId, classeId, anneeScolaireId, enseignantId), CancellationToken.None));

        stages.Verify(r => r.Ajouter(It.IsAny<Stage>()), Times.Never);
    }
}
