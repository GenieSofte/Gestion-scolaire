using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.SessionsExamen.Commands.MarquerCandidatsConvoques;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.SessionsExamen;

public class MarquerCandidatsConvoquesHandlerTests
{
    [Fact]
    public async Task Handle_fait_passer_la_session_a_convoques()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        session.Exporter(DateTime.UtcNow);
        var sessions = new Mock<ISessionExamenRepository>();
        sessions.Setup(s => s.ObtenirParIdAsync(session.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(session);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var journalAudit = new Mock<IJournalAuditRepository>();

        var handler = new MarquerCandidatsConvoquesHandler(sessions.Object, horloge.Object, journalAudit.Object, uow.Object);
        await handler.Handle(new MarquerCandidatsConvoquesCommand(etablissementId, session.Id), CancellationToken.None);

        Assert.Equal(EtapeSessionExamen.Convoques, session.Etape);
    }

    /// <summary>Point 12.4 de l'audit.</summary>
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

        var handler = new MarquerCandidatsConvoquesHandler(sessions.Object, horloge.Object, journalAudit.Object, uow.Object);
        await handler.Handle(new MarquerCandidatsConvoquesCommand(etablissementId, session.Id, utilisateurId), CancellationToken.None);

        journalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a =>
            a.UtilisateurId == utilisateurId
            && a.Module == GenieSoft.Domain.Common.ModulesAudit.Examen
            && a.Action == GenieSoft.Domain.Common.ActionsAudit.Convocation
            && a.TypeEntite == nameof(SessionExamen)
            && a.EntiteId == session.Id)), Times.Once);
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

        var handler = new MarquerCandidatsConvoquesHandler(sessions.Object, horloge.Object, journalAudit.Object, uow.Object);

        await Assert.ThrowsAsync<DomainException>(
            () => handler.Handle(new MarquerCandidatsConvoquesCommand(etablissementId, session.Id), CancellationToken.None));
    }
}
