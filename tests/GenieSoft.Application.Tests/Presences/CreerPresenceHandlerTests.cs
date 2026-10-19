using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Presences.Commands.CreerPresence;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.Presences;

public class CreerPresenceHandlerTests
{
    private static CreerPresenceHandler CreerHandler(
        Guid etablissementId, out Mock<IPresenceRepository> presences, out Mock<IEleveRepository> eleves,
        out Mock<IClasseRepository> classes, out Mock<IMotifAbsenceRepository> motifs, out Mock<IUnitOfWork> uow,
        bool eleveTrouve = true, bool classeTrouve = true, MotifAbsence? motifRetourne = null, bool motifIntrouvable = false,
        Matiere? matiereRetournee = null)
    {
        presences = new Mock<IPresenceRepository>();
        eleves = new Mock<IEleveRepository>();
        eleves.Setup(e => e.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(eleveTrouve ? new Eleve(etablissementId, "M001", "Aïcha", "Moussa", DateTime.UtcNow.AddYears(-12), Guid.NewGuid()) : null);
        classes = new Mock<IClasseRepository>();
        classes.Setup(c => c.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(classeTrouve ? new Classe(etablissementId, "6e A", Guid.NewGuid(), Guid.NewGuid(), Cycle.College, TypeEnseignement.General) : null);
        motifs = new Mock<IMotifAbsenceRepository>();
        motifs.Setup(m => m.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(motifIntrouvable ? null : motifRetourne);
        var matieres = new Mock<IMatiereRepository>();
        matieres.Setup(m => m.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(matiereRetournee);
        uow = new Mock<IUnitOfWork>();

        return new CreerPresenceHandler(presences.Object, eleves.Object, classes.Object, motifs.Object, matieres.Object, uow.Object);
    }

    [Fact]
    public async Task Handle_cree_une_presence_sans_motif_et_retourne_son_identifiant()
    {
        var etablissementId = Guid.NewGuid();
        var handler = CreerHandler(etablissementId, out var presences, out _, out _, out _, out var uow);
        var commande = new CreerPresenceCommand(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, StatutPresence.Present, null, null);

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        presences.Verify(p => p.Ajouter(It.IsAny<Presence>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_eleve_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var handler = CreerHandler(etablissementId, out _, out _, out _, out _, out _, eleveTrouve: false);
        var commande = new CreerPresenceCommand(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, StatutPresence.Present, null, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_classe_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var handler = CreerHandler(etablissementId, out _, out _, out _, out _, out _, classeTrouve: false);
        var commande = new CreerPresenceCommand(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, StatutPresence.Present, null, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_motif_absence_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var handler = CreerHandler(etablissementId, out _, out _, out _, out _, out _, motifIntrouvable: true);
        var commande = new CreerPresenceCommand(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, StatutPresence.Absent, Guid.NewGuid(), null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_motif_absence_appartient_a_un_autre_etablissement()
    {
        var etablissementId = Guid.NewGuid();
        var motifDunAutreEtablissement = new MotifAbsence("MALADIE", "Maladie", systeme: false, etablissementId: Guid.NewGuid());
        var handler = CreerHandler(etablissementId, out _, out _, out _, out _, out _, motifRetourne: motifDunAutreEtablissement);
        var commande = new CreerPresenceCommand(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, StatutPresence.Absent, Guid.NewGuid(), null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_cree_une_presence_avec_un_cours_et_conserve_son_matiereId()
    {
        var etablissementId = Guid.NewGuid();
        var matiere = new Matiere(etablissementId, "Mathématiques");
        var handler = CreerHandler(etablissementId, out var presences, out _, out _, out _, out var uow, matiereRetournee: matiere);
        var commande = new CreerPresenceCommand(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, StatutPresence.Present, null, null, matiere.Id);

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        presences.Verify(p => p.Ajouter(It.Is<Presence>(x => x.MatiereId == matiere.Id)), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_matiere_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var handler = CreerHandler(etablissementId, out _, out _, out _, out _, out _, matiereRetournee: null);
        var commande = new CreerPresenceCommand(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, StatutPresence.Present, null, null, Guid.NewGuid());

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    /// <summary>Point 10.1 de l'audit (2026-10-19).</summary>
    [Fact]
    public async Task Handle_refuse_une_matiere_archivee()
    {
        var etablissementId = Guid.NewGuid();
        var matiere = new Matiere(etablissementId, "Mathématiques");
        matiere.MarquerSupprime(null, DateTime.UtcNow);
        var handler = CreerHandler(etablissementId, out var presences, out _, out _, out _, out _, matiereRetournee: matiere);
        var commande = new CreerPresenceCommand(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, StatutPresence.Present, null, null, matiere.Id);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));

        presences.Verify(p => p.Ajouter(It.IsAny<Presence>()), Times.Never);
    }
}
