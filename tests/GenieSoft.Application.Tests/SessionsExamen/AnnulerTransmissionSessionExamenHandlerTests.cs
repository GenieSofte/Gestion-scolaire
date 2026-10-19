using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.SessionsExamen.Commands.AnnulerTransmissionSessionExamen;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.SessionsExamen;

public class AnnulerTransmissionSessionExamenHandlerTests
{
    [Fact]
    public async Task Handle_fait_revenir_la_session_a_liste_constituee()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        session.Exporter(DateTime.UtcNow);
        var sessions = new Mock<ISessionExamenRepository>();
        sessions.Setup(s => s.ObtenirParIdAsync(session.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(session);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var journalAudit = new Mock<IJournalAuditRepository>();

        var handler = new AnnulerTransmissionSessionExamenHandler(sessions.Object, horloge.Object, journalAudit.Object, uow.Object);
        await handler.Handle(new AnnulerTransmissionSessionExamenCommand(etablissementId, session.Id), CancellationToken.None);

        Assert.Equal(EtapeSessionExamen.ListeConstituee, session.Etape);
    }

    [Fact]
    public async Task Handle_persiste_une_entree_de_journal_audit_quand_un_utilisateur_est_fourni()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        session.Exporter(DateTime.UtcNow);
        var sessions = new Mock<ISessionExamenRepository>();
        sessions.Setup(s => s.ObtenirParIdAsync(session.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(session);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var utilisateurId = Guid.NewGuid();

        var handler = new AnnulerTransmissionSessionExamenHandler(sessions.Object, horloge.Object, journalAudit.Object, uow.Object);
        await handler.Handle(new AnnulerTransmissionSessionExamenCommand(etablissementId, session.Id, utilisateurId), CancellationToken.None);

        journalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a =>
            a.UtilisateurId == utilisateurId
            && a.Module == GenieSoft.Domain.Common.ModulesAudit.Examen
            && a.Action == GenieSoft.Domain.Common.ActionsAudit.Annulation
            && a.TypeEntite == nameof(SessionExamen)
            && a.EntiteId == session.Id)), Times.Once);
    }

    [Fact]
    public async Task Handle_necrit_aucune_entree_de_journal_audit_sans_utilisateur()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        session.Exporter(DateTime.UtcNow);
        var sessions = new Mock<ISessionExamenRepository>();
        sessions.Setup(s => s.ObtenirParIdAsync(session.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(session);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var journalAudit = new Mock<IJournalAuditRepository>();

        var handler = new AnnulerTransmissionSessionExamenHandler(sessions.Object, horloge.Object, journalAudit.Object, uow.Object);
        await handler.Handle(new AnnulerTransmissionSessionExamenCommand(etablissementId, session.Id), CancellationToken.None);

        journalAudit.Verify(j => j.Ajouter(It.IsAny<GenieSoft.Domain.Entities.JournalAudit>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_si_pas_encore_transmise()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        var sessions = new Mock<ISessionExamenRepository>();
        sessions.Setup(s => s.ObtenirParIdAsync(session.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(session);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var journalAudit = new Mock<IJournalAuditRepository>();

        var handler = new AnnulerTransmissionSessionExamenHandler(sessions.Object, horloge.Object, journalAudit.Object, uow.Object);

        await Assert.ThrowsAsync<DomainException>(
            () => handler.Handle(new AnnulerTransmissionSessionExamenCommand(etablissementId, session.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_deja_convoquee()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        session.Exporter(DateTime.UtcNow);
        session.MarquerConvoques(DateTime.UtcNow);
        var sessions = new Mock<ISessionExamenRepository>();
        sessions.Setup(s => s.ObtenirParIdAsync(session.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(session);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var journalAudit = new Mock<IJournalAuditRepository>();

        var handler = new AnnulerTransmissionSessionExamenHandler(sessions.Object, horloge.Object, journalAudit.Object, uow.Object);

        await Assert.ThrowsAsync<DomainException>(
            () => handler.Handle(new AnnulerTransmissionSessionExamenCommand(etablissementId, session.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_session_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var sessions = new Mock<ISessionExamenRepository>();
        sessions.Setup(s => s.ObtenirParIdAsync(sessionId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((SessionExamen?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var journalAudit = new Mock<IJournalAuditRepository>();

        var handler = new AnnulerTransmissionSessionExamenHandler(sessions.Object, horloge.Object, journalAudit.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(
            () => handler.Handle(new AnnulerTransmissionSessionExamenCommand(etablissementId, sessionId), CancellationToken.None));
    }
}
