using GenieSoft.Application.CreneauxEdt.Commands.CreerCreneau;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.CreneauxEdt;

public class CreerCreneauHandlerTests
{
    private static (Guid etablissementId, Guid classeId, Guid matiereId, Guid enseignantId, Guid anneeScolaireId) NouveauxIdentifiants() =>
        (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    private static (CreerCreneauHandler handler, Mock<ICreneauEdtRepository> creneaux, Mock<IUnitOfWork> uow) CreerHandler(
        Guid etablissementId, Guid classeId, Guid matiereId, Guid enseignantId, Guid anneeScolaireId,
        bool classeTrouvee = true, bool matiereTrouvee = true, bool enseignantTrouve = true, bool anneeScolaireTrouvee = true,
        IReadOnlyList<CreneauEdt>? creneauxExistants = null)
    {
        var creneaux = new Mock<ICreneauEdtRepository>();
        creneaux.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(creneauxExistants ?? Array.Empty<CreneauEdt>());

        var classes = new Mock<IClasseRepository>();
        classes.Setup(r => r.ObtenirParIdAsync(classeId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(classeTrouvee ? new Classe(etablissementId, "6ème A", Guid.NewGuid(), anneeScolaireId, Cycle.College, TypeEnseignement.General) : null);

        var matieres = new Mock<IMatiereRepository>();
        matieres.Setup(r => r.ObtenirParIdAsync(matiereId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(matiereTrouvee ? new Matiere(etablissementId, "Mathématiques") : null);

        var enseignants = new Mock<IEnseignantRepository>();
        enseignants.Setup(r => r.ObtenirParIdAsync(enseignantId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enseignantTrouve ? new Enseignant(etablissementId, "Amadou", "Ibrahim", Guid.NewGuid()) : null);

        var anneesScolaires = new Mock<IAnneeScolaireRepository>();
        anneesScolaires.Setup(r => r.ObtenirParIdAsync(anneeScolaireId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(anneeScolaireTrouvee ? new AnneeScolaire(etablissementId, "2026-2027", DateTime.UtcNow, DateTime.UtcNow.AddMonths(9)) : null);

        var uow = new Mock<IUnitOfWork>();
        var handler = new CreerCreneauHandler(creneaux.Object, classes.Object, matieres.Object, enseignants.Object, anneesScolaires.Object, uow.Object);

        return (handler, creneaux, uow);
    }

    [Fact]
    public async Task Handle_cree_un_creneau_et_retourne_son_identifiant()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, creneaux, uow) = CreerHandler(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId);

        var id = await handler.Handle(
            new CreerCreneauCommand(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
                1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), "Salle 12"),
            CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        creneaux.Verify(r => r.Ajouter(It.Is<CreneauEdt>(c => c.Id == id && c.Salle == "Salle 12")), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_la_classe_nappartient_pas_a_letablissement()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, creneaux, _) = CreerHandler(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId, classeTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerCreneauCommand(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null),
            CancellationToken.None));

        creneaux.Verify(r => r.Ajouter(It.IsAny<CreneauEdt>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_la_matiere_nappartient_pas_a_letablissement()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, creneaux, _) = CreerHandler(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId, matiereTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerCreneauCommand(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null),
            CancellationToken.None));

        creneaux.Verify(r => r.Ajouter(It.IsAny<CreneauEdt>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_lenseignant_nappartient_pas_a_letablissement()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, creneaux, _) = CreerHandler(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId, enseignantTrouve: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerCreneauCommand(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null),
            CancellationToken.None));

        creneaux.Verify(r => r.Ajouter(It.IsAny<CreneauEdt>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_lannee_scolaire_nappartient_pas_a_letablissement()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var (handler, creneaux, _) = CreerHandler(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId, anneeScolaireTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new CreerCreneauCommand(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null),
            CancellationToken.None));

        creneaux.Verify(r => r.Ajouter(It.IsAny<CreneauEdt>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_DomainException_et_ne_persiste_rien_si_lenseignant_a_deja_un_creneau_chevauchant()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var creneauExistant = new CreneauEdt(etablissementId, Guid.NewGuid(), Guid.NewGuid(), enseignantId, anneeScolaireId,
            1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));
        var (handler, creneaux, uow) = CreerHandler(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
            creneauxExistants: new[] { creneauExistant });

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new CreerCreneauCommand(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
                1, new TimeSpan(8, 30, 0), new TimeSpan(9, 30, 0), null),
            CancellationToken.None));

        creneaux.Verify(r => r.Ajouter(It.IsAny<CreneauEdt>()), Times.Never);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
