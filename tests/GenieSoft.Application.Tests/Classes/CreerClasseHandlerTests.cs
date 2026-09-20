using GenieSoft.Application.Classes.Commands.CreerClasse;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Classes;

public class CreerClasseHandlerTests
{
    private static (CreerClasseHandler handler, Mock<IClasseRepository> classes, Mock<IUnitOfWork> uow) CreerHandler(
        Guid etablissementId, Guid niveauClasseId, Guid anneeScolaireId, Guid? filiereId,
        bool niveauClasseTrouve = true, bool anneeScolaireTrouvee = true, bool filiereTrouvee = true)
    {
        var classes = new Mock<IClasseRepository>();

        var niveauxClasses = new Mock<INiveauClasseRepository>();
        niveauxClasses.Setup(r => r.ObtenirParIdAsync(niveauClasseId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(niveauClasseTrouve ? new NiveauClasse(etablissementId, "6ème", Cycle.College) : null);

        var anneesScolaires = new Mock<IAnneeScolaireRepository>();
        anneesScolaires.Setup(r => r.ObtenirParIdAsync(anneeScolaireId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(anneeScolaireTrouvee
                ? new AnneeScolaire(etablissementId, "2026-2027", DateTime.UtcNow, DateTime.UtcNow.AddMonths(9))
                : null);

        var filieres = new Mock<IFiliereRepository>();
        if (filiereId.HasValue)
        {
            filieres.Setup(r => r.ObtenirParIdAsync(filiereId.Value, etablissementId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(filiereTrouvee ? new Filiere(etablissementId, "Série C", Guid.NewGuid()) : null);
        }

        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerClasseHandler(classes.Object, niveauxClasses.Object, anneesScolaires.Object, filieres.Object, uow.Object);

        return (handler, classes, uow);
    }

    [Fact]
    public async Task Handle_cree_une_classe_et_retourne_son_identifiant()
    {
        var etablissementId = Guid.NewGuid();
        var niveauClasseId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var (handler, classes, uow) = CreerHandler(etablissementId, niveauClasseId, anneeScolaireId, filiereId: null);

        var id = await handler.Handle(
            new CreerClasseCommand(etablissementId, "6ème A", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General, null, null, null),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        classes.Verify(r => r.Ajouter(It.IsAny<Classe>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_niveau_de_classe_nappartient_pas_a_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var niveauClasseId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var (handler, classes, _) = CreerHandler(etablissementId, niveauClasseId, anneeScolaireId, filiereId: null, niveauClasseTrouve: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerClasseCommand(etablissementId, "6ème A", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General, null, null, null),
            CancellationToken.None));

        classes.Verify(r => r.Ajouter(It.IsAny<Classe>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_lannee_scolaire_nappartient_pas_a_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var niveauClasseId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var (handler, classes, _) = CreerHandler(etablissementId, niveauClasseId, anneeScolaireId, filiereId: null, anneeScolaireTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerClasseCommand(etablissementId, "6ème A", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General, null, null, null),
            CancellationToken.None));

        classes.Verify(r => r.Ajouter(It.IsAny<Classe>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_la_filiere_nappartient_pas_a_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var niveauClasseId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var filiereId = Guid.NewGuid();
        var (handler, classes, _) = CreerHandler(etablissementId, niveauClasseId, anneeScolaireId, filiereId, filiereTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerClasseCommand(etablissementId, "Terminale C", niveauClasseId, anneeScolaireId, Cycle.Lycee, TypeEnseignement.General, filiereId, null, null),
            CancellationToken.None));

        classes.Verify(r => r.Ajouter(It.IsAny<Classe>()), Times.Never);
    }
}
