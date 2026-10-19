using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.SessionsExamen.Commands.EnregistrerResultatCandidat;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.SessionsExamen;

public class EnregistrerResultatCandidatHandlerTests
{
    private static SessionExamen CreerSessionConvoquee(Guid etablissementId)
    {
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        session.Exporter(DateTime.UtcNow);
        session.MarquerConvoques(DateTime.UtcNow);
        return session;
    }

    [Fact]
    public async Task Handle_refuse_si_la_session_nest_pas_encore_convoquee()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        var candidat = new CandidatExamen(etablissementId, session.Id, Guid.NewGuid(), Guid.NewGuid());

        var sessions = new Mock<ISessionExamenRepository>();
        sessions.Setup(s => s.ObtenirParIdAsync(session.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(session);
        var candidats = new Mock<ICandidatExamenRepository>();
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var journalAudit = new Mock<IJournalAuditRepository>();

        var handler = new EnregistrerResultatCandidatHandler(sessions.Object, candidats.Object, horloge.Object, journalAudit.Object, uow.Object);
        var commande = new EnregistrerResultatCandidatCommand(etablissementId, session.Id, candidat.Id, ResultatExamen.Admis);

        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_enregistre_le_resultat_et_ne_fait_pas_encore_passer_la_session_a_resultats_recus_sil_reste_des_candidats_en_attente()
    {
        var etablissementId = Guid.NewGuid();
        var session = CreerSessionConvoquee(etablissementId);
        var candidat1 = new CandidatExamen(etablissementId, session.Id, Guid.NewGuid(), Guid.NewGuid());
        var candidat2 = new CandidatExamen(etablissementId, session.Id, Guid.NewGuid(), Guid.NewGuid());

        var sessions = new Mock<ISessionExamenRepository>();
        sessions.Setup(s => s.ObtenirParIdAsync(session.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(session);
        var candidats = new Mock<ICandidatExamenRepository>();
        candidats.Setup(c => c.ObtenirParIdAsync(candidat1.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(candidat1);
        candidats.Setup(c => c.ObtenirParSessionAsync(session.Id, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([candidat1, candidat2]);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var journalAudit = new Mock<IJournalAuditRepository>();

        var handler = new EnregistrerResultatCandidatHandler(sessions.Object, candidats.Object, horloge.Object, journalAudit.Object, uow.Object);
        var commande = new EnregistrerResultatCandidatCommand(etablissementId, session.Id, candidat1.Id, ResultatExamen.Admis);

        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(ResultatExamen.Admis, candidat1.Resultat);
        Assert.Equal(EtapeSessionExamen.Convoques, session.Etape);
    }

    /// <summary>Point 12.4 de l'audit.</summary>
    [Fact]
    public async Task Handle_persiste_une_entree_de_journal_audit_quand_un_utilisateur_est_fourni()
    {
        var etablissementId = Guid.NewGuid();
        var session = CreerSessionConvoquee(etablissementId);
        var candidat1 = new CandidatExamen(etablissementId, session.Id, Guid.NewGuid(), Guid.NewGuid());

        var sessions = new Mock<ISessionExamenRepository>();
        sessions.Setup(s => s.ObtenirParIdAsync(session.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(session);
        var candidats = new Mock<ICandidatExamenRepository>();
        candidats.Setup(c => c.ObtenirParIdAsync(candidat1.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(candidat1);
        candidats.Setup(c => c.ObtenirParSessionAsync(session.Id, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([candidat1]);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var journalAudit = new Mock<IJournalAuditRepository>();
        var utilisateurId = Guid.NewGuid();

        var handler = new EnregistrerResultatCandidatHandler(sessions.Object, candidats.Object, horloge.Object, journalAudit.Object, uow.Object);
        var commande = new EnregistrerResultatCandidatCommand(etablissementId, session.Id, candidat1.Id, ResultatExamen.Admis, utilisateurId);

        await handler.Handle(commande, CancellationToken.None);

        journalAudit.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a =>
            a.UtilisateurId == utilisateurId
            && a.Module == GenieSoft.Domain.Common.ModulesAudit.Examen
            && a.Action == GenieSoft.Domain.Common.ActionsAudit.EnregistrementResultat
            && a.TypeEntite == nameof(CandidatExamen)
            && a.EntiteId == candidat1.Id
            && a.NouvellesValeurs!.Contains("Admis"))), Times.Once);
    }

    [Fact]
    public async Task Handle_fait_passer_la_session_a_resultats_recus_quand_tous_les_candidats_ont_un_resultat()
    {
        var etablissementId = Guid.NewGuid();
        var session = CreerSessionConvoquee(etablissementId);
        var candidat1 = new CandidatExamen(etablissementId, session.Id, Guid.NewGuid(), Guid.NewGuid());
        var candidat2 = new CandidatExamen(etablissementId, session.Id, Guid.NewGuid(), Guid.NewGuid());
        candidat2.DefinirResultat(ResultatExamen.Ajourne, DateTime.UtcNow);

        var sessions = new Mock<ISessionExamenRepository>();
        sessions.Setup(s => s.ObtenirParIdAsync(session.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(session);
        var candidats = new Mock<ICandidatExamenRepository>();
        candidats.Setup(c => c.ObtenirParIdAsync(candidat1.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(candidat1);
        candidats.Setup(c => c.ObtenirParSessionAsync(session.Id, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([candidat1, candidat2]);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var journalAudit = new Mock<IJournalAuditRepository>();

        var handler = new EnregistrerResultatCandidatHandler(sessions.Object, candidats.Object, horloge.Object, journalAudit.Object, uow.Object);
        var commande = new EnregistrerResultatCandidatCommand(etablissementId, session.Id, candidat1.Id, ResultatExamen.Admis);

        await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(EtapeSessionExamen.ResultatsRecus, session.Etape);
    }

    [Fact]
    public async Task Handle_refuse_si_le_candidat_nappartient_pas_a_cette_session()
    {
        var etablissementId = Guid.NewGuid();
        var session = CreerSessionConvoquee(etablissementId);
        var candidatDuneAutreSession = new CandidatExamen(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        var sessions = new Mock<ISessionExamenRepository>();
        sessions.Setup(s => s.ObtenirParIdAsync(session.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(session);
        var candidats = new Mock<ICandidatExamenRepository>();
        candidats.Setup(c => c.ObtenirParIdAsync(candidatDuneAutreSession.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(candidatDuneAutreSession);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var journalAudit = new Mock<IJournalAuditRepository>();

        var handler = new EnregistrerResultatCandidatHandler(sessions.Object, candidats.Object, horloge.Object, journalAudit.Object, uow.Object);
        var commande = new EnregistrerResultatCandidatCommand(etablissementId, session.Id, candidatDuneAutreSession.Id, ResultatExamen.Admis);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
