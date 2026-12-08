using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Inscriptions.Commands.CreerInscription;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Inscriptions;

public class CreerInscriptionHandlerTests
{
    private static (Guid etablissementId, Guid eleveId, Guid anneeScolaireId, Guid classeId) NouveauxIdentifiants() =>
        (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    private static (CreerInscriptionHandler handler, Mock<IInscriptionRepository> inscriptions) CreerHandler(
        Guid etablissementId, Guid eleveId, Guid anneeScolaireId, Guid classeId,
        bool eleveTrouve = true, bool anneeScolaireTrouvee = true, bool classeTrouvee = true,
        bool inscriptionExistanteDeja = false)
    {
        var inscriptions = new Mock<IInscriptionRepository>();
        inscriptions.Setup(r => r.ExisteInscriptionPourAnneeAsync(eleveId, anneeScolaireId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(inscriptionExistanteDeja);

        var eleves = new Mock<IEleveRepository>();
        eleves.Setup(r => r.ObtenirParIdAsync(eleveId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(eleveTrouve
                ? new Eleve(etablissementId, "MAT-001", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid())
                : null);

        var anneesScolaires = new Mock<IAnneeScolaireRepository>();
        anneesScolaires.Setup(r => r.ObtenirParIdAsync(anneeScolaireId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(anneeScolaireTrouvee
                ? new AnneeScolaire(etablissementId, "2026-2027", DateTime.UtcNow, DateTime.UtcNow.AddMonths(9))
                : null);

        var classes = new Mock<IClasseRepository>();
        classes.Setup(r => r.ObtenirParIdAsync(classeId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(classeTrouvee
                ? new Classe(etablissementId, "6ème A", Guid.NewGuid(), anneeScolaireId, Cycle.College, TypeEnseignement.General)
                : null);

        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerInscriptionHandler(inscriptions.Object, eleves.Object, anneesScolaires.Object, classes.Object, uow.Object);

        return (handler, inscriptions);
    }

    [Fact]
    public async Task Handle_cree_une_inscription_et_retourne_son_identifiant()
    {
        var (etablissementId, eleveId, anneeScolaireId, classeId) = NouveauxIdentifiants();
        var (handler, inscriptions) = CreerHandler(etablissementId, eleveId, anneeScolaireId, classeId);

        var id = await handler.Handle(
            new CreerInscriptionCommand(etablissementId, eleveId, anneeScolaireId, classeId, TypeInscription.Nouvelle),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        inscriptions.Verify(r => r.Ajouter(It.IsAny<Inscription>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_leleve_nappartient_pas_a_letablissement()
    {
        var (etablissementId, eleveId, anneeScolaireId, classeId) = NouveauxIdentifiants();
        var (handler, inscriptions) = CreerHandler(etablissementId, eleveId, anneeScolaireId, classeId, eleveTrouve: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerInscriptionCommand(etablissementId, eleveId, anneeScolaireId, classeId, TypeInscription.Nouvelle),
            CancellationToken.None));

        inscriptions.Verify(r => r.Ajouter(It.IsAny<Inscription>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_lannee_scolaire_nappartient_pas_a_letablissement()
    {
        var (etablissementId, eleveId, anneeScolaireId, classeId) = NouveauxIdentifiants();
        var (handler, inscriptions) = CreerHandler(etablissementId, eleveId, anneeScolaireId, classeId, anneeScolaireTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerInscriptionCommand(etablissementId, eleveId, anneeScolaireId, classeId, TypeInscription.Nouvelle),
            CancellationToken.None));

        inscriptions.Verify(r => r.Ajouter(It.IsAny<Inscription>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_la_classe_nappartient_pas_a_letablissement()
    {
        var (etablissementId, eleveId, anneeScolaireId, classeId) = NouveauxIdentifiants();
        var (handler, inscriptions) = CreerHandler(etablissementId, eleveId, anneeScolaireId, classeId, classeTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerInscriptionCommand(etablissementId, eleveId, anneeScolaireId, classeId, TypeInscription.Nouvelle),
            CancellationToken.None));

        inscriptions.Verify(r => r.Ajouter(It.IsAny<Inscription>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_InscriptionDejaExistanteException_si_leleve_a_deja_une_inscription_pour_cette_annee()
    {
        var (etablissementId, eleveId, anneeScolaireId, classeId) = NouveauxIdentifiants();
        var (handler, inscriptions) = CreerHandler(etablissementId, eleveId, anneeScolaireId, classeId, inscriptionExistanteDeja: true);

        await Assert.ThrowsAsync<InscriptionDejaExistanteException>(() => handler.Handle(
            new CreerInscriptionCommand(etablissementId, eleveId, anneeScolaireId, classeId, TypeInscription.Nouvelle),
            CancellationToken.None));

        inscriptions.Verify(r => r.Ajouter(It.IsAny<Inscription>()), Times.Never);
    }
}
