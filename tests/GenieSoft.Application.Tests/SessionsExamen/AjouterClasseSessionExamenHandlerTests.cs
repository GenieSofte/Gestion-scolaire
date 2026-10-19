using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.SessionsExamen.Commands.AjouterClasseSessionExamen;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.SessionsExamen;

public class AjouterClasseSessionExamenHandlerTests
{
    private static (AjouterClasseSessionExamenHandler Handler, Mock<ICandidatExamenRepository> Candidats, Mock<IJournalAuditRepository> JournalAudit)
        CreerHandler(
            Guid etablissementId, SessionExamen session, Guid classeId,
            bool classeTrouvee = true, IReadOnlyList<Eleve>? eleves = null, IReadOnlyList<Inscription>? inscriptions = null,
            IReadOnlyList<CandidatExamen>? candidatsExistants = null, TypeExamen? typeExamenAssocieNiveau = TypeExamen.Bepc)
    {
        var niveauClasseId = Guid.NewGuid();

        var sessions = new Mock<ISessionExamenRepository>();
        sessions.Setup(s => s.ObtenirParIdAsync(session.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(session);

        var classes = new Mock<IClasseRepository>();
        classes.Setup(c => c.ObtenirParIdAsync(classeId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(classeTrouvee ? new Classe(etablissementId, "3ème A", niveauClasseId, Guid.NewGuid(), Cycle.College, TypeEnseignement.General) : null);

        var niveauxClasses = new Mock<INiveauClasseRepository>();
        niveauxClasses.Setup(n => n.ObtenirParIdAsync(niveauClasseId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new NiveauClasse(etablissementId, "3ème", Cycle.College, typeExamenAssocieNiveau));

        var inscriptionsRepo = new Mock<IInscriptionRepository>();
        inscriptionsRepo.Setup(i => i.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(inscriptions ?? []);

        var elevesRepo = new Mock<IEleveRepository>();
        elevesRepo.Setup(e => e.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(eleves ?? []);

        var candidats = new Mock<ICandidatExamenRepository>();
        candidats.Setup(c => c.ObtenirParSessionAsync(session.Id, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(candidatsExistants ?? []);

        var horloge = new Mock<IDateTimeProvider>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = new Mock<IUnitOfWork>();

        var handler = new AjouterClasseSessionExamenHandler(
            sessions.Object, classes.Object, niveauxClasses.Object, inscriptionsRepo.Object, elevesRepo.Object,
            candidats.Object, horloge.Object, journalAudit.Object, uow.Object);

        return (handler, candidats, journalAudit);
    }

    [Fact]
    public async Task Handle_ajoute_un_candidat_par_eleve_actif_inscrit_dans_la_classe()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        var classeId = Guid.NewGuid();
        var eleve = new Eleve(etablissementId, "M001", "Aïcha", "Moussa", DateTime.UtcNow.AddYears(-15), Guid.NewGuid());
        var inscriptions = new List<Inscription> { new(etablissementId, eleve.Id, Guid.NewGuid(), classeId, TypeInscription.Nouvelle) };

        var (handler, candidats, _) = CreerHandler(etablissementId, session, classeId, eleves: [eleve], inscriptions: inscriptions);

        var nombreAjoutes = await handler.Handle(new AjouterClasseSessionExamenCommand(etablissementId, session.Id, classeId), CancellationToken.None);

        Assert.Equal(1, nombreAjoutes);
        candidats.Verify(c => c.Ajouter(It.Is<CandidatExamen>(x => x.EleveId == eleve.Id && x.ClasseId == classeId)), Times.Once);
    }

    [Fact]
    public async Task Handle_najoute_pas_un_eleve_deja_candidat_de_la_session()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        var classeId = Guid.NewGuid();
        var eleveDejaCandidat = new Eleve(etablissementId, "M001", "Aïcha", "Moussa", DateTime.UtcNow.AddYears(-15), Guid.NewGuid());
        var inscriptions = new List<Inscription> { new(etablissementId, eleveDejaCandidat.Id, Guid.NewGuid(), classeId, TypeInscription.Nouvelle) };
        var candidatExistant = new CandidatExamen(etablissementId, session.Id, eleveDejaCandidat.Id, classeId);

        var (handler, candidats, _) = CreerHandler(
            etablissementId, session, classeId, eleves: [eleveDejaCandidat], inscriptions: inscriptions, candidatsExistants: [candidatExistant]);

        await Assert.ThrowsAsync<ErreurValidationException>(
            () => handler.Handle(new AjouterClasseSessionExamenCommand(etablissementId, session.Id, classeId), CancellationToken.None));

        candidats.Verify(c => c.Ajouter(It.IsAny<CandidatExamen>()), Times.Never);
    }

    [Fact]
    public async Task Handle_persiste_une_entree_de_journal_audit_quand_un_utilisateur_est_fourni()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        var classeId = Guid.NewGuid();
        var eleve = new Eleve(etablissementId, "M001", "Aïcha", "Moussa", DateTime.UtcNow.AddYears(-15), Guid.NewGuid());
        var inscriptions = new List<Inscription> { new(etablissementId, eleve.Id, Guid.NewGuid(), classeId, TypeInscription.Nouvelle) };
        var (handler, _, journalAudit) = CreerHandler(etablissementId, session, classeId, eleves: [eleve], inscriptions: inscriptions);
        var utilisateurId = Guid.NewGuid();

        await handler.Handle(new AjouterClasseSessionExamenCommand(etablissementId, session.Id, classeId, utilisateurId), CancellationToken.None);

        journalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a =>
            a.UtilisateurId == utilisateurId
            && a.Module == GenieSoft.Domain.Common.ModulesAudit.Examen
            && a.Action == GenieSoft.Domain.Common.ActionsAudit.AjoutCandidats
            && a.TypeEntite == nameof(SessionExamen)
            && a.EntiteId == session.Id)), Times.Once);
    }

    [Fact]
    public async Task Handle_necrit_aucune_entree_de_journal_audit_sans_utilisateur()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        var classeId = Guid.NewGuid();
        var eleve = new Eleve(etablissementId, "M001", "Aïcha", "Moussa", DateTime.UtcNow.AddYears(-15), Guid.NewGuid());
        var inscriptions = new List<Inscription> { new(etablissementId, eleve.Id, Guid.NewGuid(), classeId, TypeInscription.Nouvelle) };
        var (handler, _, journalAudit) = CreerHandler(etablissementId, session, classeId, eleves: [eleve], inscriptions: inscriptions);

        await handler.Handle(new AjouterClasseSessionExamenCommand(etablissementId, session.Id, classeId), CancellationToken.None);

        journalAudit.Verify(j => j.Ajouter(It.IsAny<GenieSoft.Domain.Entities.JournalAudit>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_si_la_session_est_deja_transmise()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        session.Exporter(DateTime.UtcNow);
        var classeId = Guid.NewGuid();
        var (handler, candidats, _) = CreerHandler(etablissementId, session, classeId);

        await Assert.ThrowsAsync<ErreurValidationException>(
            () => handler.Handle(new AjouterClasseSessionExamenCommand(etablissementId, session.Id, classeId), CancellationToken.None));

        candidats.Verify(c => c.Ajouter(It.IsAny<CandidatExamen>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_si_classe_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        var classeId = Guid.NewGuid();
        var (handler, _, _) = CreerHandler(etablissementId, session, classeId, classeTrouvee: false);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(
            () => handler.Handle(new AjouterClasseSessionExamenCommand(etablissementId, session.Id, classeId), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_le_niveau_de_la_classe_nest_pas_associe_a_ce_type_dexamen()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        var classeId = Guid.NewGuid();
        var (handler, _, _) = CreerHandler(etablissementId, session, classeId, typeExamenAssocieNiveau: TypeExamen.Baccalaureat);

        await Assert.ThrowsAsync<ErreurValidationException>(
            () => handler.Handle(new AjouterClasseSessionExamenCommand(etablissementId, session.Id, classeId), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_aucun_nouvel_eleve_actif_dans_la_classe()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        var classeId = Guid.NewGuid();
        var (handler, _, _) = CreerHandler(etablissementId, session, classeId, eleves: [], inscriptions: []);

        await Assert.ThrowsAsync<ErreurValidationException>(
            () => handler.Handle(new AjouterClasseSessionExamenCommand(etablissementId, session.Id, classeId), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_session_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var classeId = Guid.NewGuid();

        var sessions = new Mock<ISessionExamenRepository>();
        sessions.Setup(s => s.ObtenirParIdAsync(sessionId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((SessionExamen?)null);
        var classes = new Mock<IClasseRepository>();
        var niveauxClasses = new Mock<INiveauClasseRepository>();
        var inscriptionsRepo = new Mock<IInscriptionRepository>();
        var elevesRepo = new Mock<IEleveRepository>();
        var candidats = new Mock<ICandidatExamenRepository>();
        var horloge = new Mock<IDateTimeProvider>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = new Mock<IUnitOfWork>();

        var handler = new AjouterClasseSessionExamenHandler(
            sessions.Object, classes.Object, niveauxClasses.Object, inscriptionsRepo.Object, elevesRepo.Object,
            candidats.Object, horloge.Object, journalAudit.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(
            () => handler.Handle(new AjouterClasseSessionExamenCommand(etablissementId, sessionId, classeId), CancellationToken.None));
    }
}
