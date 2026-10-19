using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.SessionsExamen.Commands.AjouterCandidatsDetectes;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.SessionsExamen;

public class AjouterCandidatsDetectesHandlerTests
{
    private static (AjouterCandidatsDetectesHandler Handler, Mock<ICandidatExamenRepository> Candidats, Mock<IJournalAuditRepository> JournalAudit)
        CreerHandler(
            Guid etablissementId, SessionExamen session,
            IReadOnlyList<CandidatExamen>? candidatsExistants = null, IReadOnlyList<Inscription>? inscriptions = null, IReadOnlyList<Eleve>? eleves = null)
    {
        var sessions = new Mock<ISessionExamenRepository>();
        sessions.Setup(s => s.ObtenirParIdAsync(session.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(session);

        var candidats = new Mock<ICandidatExamenRepository>();
        candidats.Setup(c => c.ObtenirParSessionAsync(session.Id, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(candidatsExistants ?? []);

        var inscriptionsRepo = new Mock<IInscriptionRepository>();
        inscriptionsRepo.Setup(i => i.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(inscriptions ?? []);

        var elevesRepo = new Mock<IEleveRepository>();
        elevesRepo.Setup(e => e.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(eleves ?? []);

        var horloge = new Mock<IDateTimeProvider>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = new Mock<IUnitOfWork>();

        var handler = new AjouterCandidatsDetectesHandler(
            sessions.Object, candidats.Object, inscriptionsRepo.Object, elevesRepo.Object, horloge.Object, journalAudit.Object, uow.Object);

        return (handler, candidats, journalAudit);
    }

    [Fact]
    public async Task Handle_ajoute_les_candidats_detectes()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        var classeId = Guid.NewGuid();
        var eleveCandidat = new Eleve(etablissementId, "M001", "Aïcha", "Moussa", DateTime.UtcNow.AddYears(-15), Guid.NewGuid());
        var eleveDetecte = new Eleve(etablissementId, "M002", "Fati", "Garba", DateTime.UtcNow.AddYears(-15), Guid.NewGuid());

        var candidatExistant = new CandidatExamen(etablissementId, session.Id, eleveCandidat.Id, classeId);
        var inscriptions = new List<Inscription>
        {
            new(etablissementId, eleveCandidat.Id, Guid.NewGuid(), classeId, TypeInscription.Nouvelle),
            new(etablissementId, eleveDetecte.Id, Guid.NewGuid(), classeId, TypeInscription.Nouvelle),
        };

        var (handler, candidats, _) = CreerHandler(
            etablissementId, session, candidatsExistants: [candidatExistant], inscriptions: inscriptions, eleves: [eleveCandidat, eleveDetecte]);

        var nombreAjoutes = await handler.Handle(new AjouterCandidatsDetectesCommand(etablissementId, session.Id), CancellationToken.None);

        Assert.Equal(1, nombreAjoutes);
        candidats.Verify(c => c.Ajouter(It.Is<CandidatExamen>(x => x.EleveId == eleveDetecte.Id && x.ClasseId == classeId)), Times.Once);
    }

    [Fact]
    public async Task Handle_persiste_une_entree_de_journal_audit_quand_un_utilisateur_est_fourni()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        var classeId = Guid.NewGuid();
        var eleveCandidat = new Eleve(etablissementId, "M001", "Aïcha", "Moussa", DateTime.UtcNow.AddYears(-15), Guid.NewGuid());
        var eleveDetecte = new Eleve(etablissementId, "M002", "Fati", "Garba", DateTime.UtcNow.AddYears(-15), Guid.NewGuid());
        var candidatExistant = new CandidatExamen(etablissementId, session.Id, eleveCandidat.Id, classeId);
        var inscriptions = new List<Inscription>
        {
            new(etablissementId, eleveCandidat.Id, Guid.NewGuid(), classeId, TypeInscription.Nouvelle),
            new(etablissementId, eleveDetecte.Id, Guid.NewGuid(), classeId, TypeInscription.Nouvelle),
        };
        var (handler, _, journalAudit) = CreerHandler(
            etablissementId, session, candidatsExistants: [candidatExistant], inscriptions: inscriptions, eleves: [eleveCandidat, eleveDetecte]);
        var utilisateurId = Guid.NewGuid();

        await handler.Handle(new AjouterCandidatsDetectesCommand(etablissementId, session.Id, utilisateurId), CancellationToken.None);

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
        var eleveDetecte = new Eleve(etablissementId, "M002", "Fati", "Garba", DateTime.UtcNow.AddYears(-15), Guid.NewGuid());
        var inscriptions = new List<Inscription> { new(etablissementId, eleveDetecte.Id, Guid.NewGuid(), classeId, TypeInscription.Nouvelle) };
        var candidatExistant = new CandidatExamen(etablissementId, session.Id, Guid.NewGuid(), classeId);
        var (handler, _, journalAudit) = CreerHandler(
            etablissementId, session, candidatsExistants: [candidatExistant], inscriptions: inscriptions, eleves: [eleveDetecte]);

        await handler.Handle(new AjouterCandidatsDetectesCommand(etablissementId, session.Id), CancellationToken.None);

        journalAudit.Verify(j => j.Ajouter(It.IsAny<GenieSoft.Domain.Entities.JournalAudit>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_si_aucun_candidat_detecte()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        var (handler, candidats, _) = CreerHandler(etablissementId, session);

        await Assert.ThrowsAsync<ErreurValidationException>(
            () => handler.Handle(new AjouterCandidatsDetectesCommand(etablissementId, session.Id), CancellationToken.None));

        candidats.Verify(c => c.Ajouter(It.IsAny<CandidatExamen>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_si_la_session_est_deja_transmise()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        session.Exporter(DateTime.UtcNow);
        var (handler, candidats, _) = CreerHandler(etablissementId, session);

        await Assert.ThrowsAsync<ErreurValidationException>(
            () => handler.Handle(new AjouterCandidatsDetectesCommand(etablissementId, session.Id), CancellationToken.None));

        candidats.Verify(c => c.Ajouter(It.IsAny<CandidatExamen>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_si_session_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var sessions = new Mock<ISessionExamenRepository>();
        sessions.Setup(s => s.ObtenirParIdAsync(sessionId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((SessionExamen?)null);
        var candidats = new Mock<ICandidatExamenRepository>();
        var inscriptionsRepo = new Mock<IInscriptionRepository>();
        var elevesRepo = new Mock<IEleveRepository>();
        var horloge = new Mock<IDateTimeProvider>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var uow = new Mock<IUnitOfWork>();

        var handler = new AjouterCandidatsDetectesHandler(
            sessions.Object, candidats.Object, inscriptionsRepo.Object, elevesRepo.Object, horloge.Object, journalAudit.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(
            () => handler.Handle(new AjouterCandidatsDetectesCommand(etablissementId, sessionId), CancellationToken.None));
    }
}
