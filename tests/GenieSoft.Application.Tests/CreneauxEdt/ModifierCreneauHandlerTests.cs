using GenieSoft.Application.CreneauxEdt.Commands.ModifierCreneau;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.CreneauxEdt;

public class ModifierCreneauHandlerTests
{
    private static (ModifierCreneauHandler handler, Mock<ICreneauEdtRepository> creneaux, Mock<IUnitOfWork> uow, CreneauEdt creneau) CreerHandler(
        Guid etablissementId, Guid matiereId, Guid enseignantId,
        bool matiereTrouvee = true, bool enseignantTrouve = true,
        IReadOnlyList<CreneauEdt>? autresCreneaux = null,
        Guid? anneeScolaireId = null)
    {
        var creneau = new CreneauEdt(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), anneeScolaireId ?? Guid.NewGuid(),
            1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), "Salle 1");

        var creneaux = new Mock<ICreneauEdtRepository>();
        creneaux.Setup(r => r.ObtenirParIdAsync(creneau.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(creneau);
        var tousLesCreneaux = (autresCreneaux ?? Array.Empty<CreneauEdt>()).Append(creneau).ToList();
        creneaux.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(tousLesCreneaux);

        var matieres = new Mock<IMatiereRepository>();
        matieres.Setup(r => r.ObtenirParIdAsync(matiereId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(matiereTrouvee ? new Matiere(etablissementId, "Physique-Chimie") : null);

        var enseignants = new Mock<IEnseignantRepository>();
        enseignants.Setup(r => r.ObtenirParIdAsync(enseignantId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enseignantTrouve ? new Enseignant(etablissementId, "Fatouma", "Oumarou", Guid.NewGuid()) : null);

        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);

        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierCreneauHandler(creneaux.Object, matieres.Object, enseignants.Object, horloge.Object, uow.Object);

        return (handler, creneaux, uow, creneau);
    }

    [Fact]
    public async Task Handle_modifie_le_creneau()
    {
        var etablissementId = Guid.NewGuid();
        var matiereId = Guid.NewGuid();
        var enseignantId = Guid.NewGuid();
        var (handler, _, uow, creneau) = CreerHandler(etablissementId, matiereId, enseignantId);

        await handler.Handle(
            new ModifierCreneauCommand(etablissementId, creneau.Id, matiereId, enseignantId, 3, TimeSpan.FromHours(14), TimeSpan.FromHours(15), "Salle 9"),
            CancellationToken.None);

        Assert.Equal(matiereId, creneau.MatiereId);
        Assert.Equal(enseignantId, creneau.EnseignantId);
        Assert.Equal(3, creneau.JourSemaine);
        Assert.Equal(TimeSpan.FromHours(14), creneau.HeureDebut);
        Assert.Equal("Salle 9", creneau.Salle);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_le_creneau_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var matiereId = Guid.NewGuid();
        var enseignantId = Guid.NewGuid();
        var (handler, creneaux, _, _) = CreerHandler(etablissementId, matiereId, enseignantId);
        creneaux.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((CreneauEdt?)null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new ModifierCreneauCommand(etablissementId, Guid.NewGuid(), matiereId, enseignantId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_la_matiere_nappartient_pas_a_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var matiereId = Guid.NewGuid();
        var enseignantId = Guid.NewGuid();
        var (handler, _, _, creneau) = CreerHandler(etablissementId, matiereId, enseignantId, matiereTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new ModifierCreneauCommand(etablissementId, creneau.Id, matiereId, enseignantId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_lenseignant_nappartient_pas_a_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var matiereId = Guid.NewGuid();
        var enseignantId = Guid.NewGuid();
        var (handler, _, _, creneau) = CreerHandler(etablissementId, matiereId, enseignantId, enseignantTrouve: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new ModifierCreneauCommand(etablissementId, creneau.Id, matiereId, enseignantId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_leve_DomainException_si_le_nouvel_horaire_chevauche_un_autre_creneau_du_meme_enseignant()
    {
        var etablissementId = Guid.NewGuid();
        var matiereId = Guid.NewGuid();
        var enseignantId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var autreCreneauDuMemeEnseignant = new CreneauEdt(etablissementId, Guid.NewGuid(), Guid.NewGuid(), enseignantId, anneeScolaireId,
            2, TimeSpan.FromHours(14), TimeSpan.FromHours(15));
        var (handler, _, uow, creneau) = CreerHandler(etablissementId, matiereId, enseignantId, autresCreneaux: new[] { autreCreneauDuMemeEnseignant }, anneeScolaireId: anneeScolaireId);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new ModifierCreneauCommand(etablissementId, creneau.Id, matiereId, enseignantId, 2, new TimeSpan(14, 30, 0), new TimeSpan(15, 30, 0), null),
            CancellationToken.None));

        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_naccepte_aucun_conflit_avec_luimeme_lorsque_lhoraire_ne_change_pas()
    {
        var etablissementId = Guid.NewGuid();
        var matiereId = Guid.NewGuid();
        var enseignantId = Guid.NewGuid();
        var (handler, _, uow, creneau) = CreerHandler(etablissementId, matiereId, enseignantId);

        // Même jour/horaire que la création initiale : le créneau ne doit pas se voir refuser à cause de lui-même.
        await handler.Handle(
            new ModifierCreneauCommand(etablissementId, creneau.Id, matiereId, enseignantId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), "Salle 2"),
            CancellationToken.None);

        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
