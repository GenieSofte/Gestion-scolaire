using GenieSoft.Application.SessionsExamen.Queries.DetecterNouveauxCandidats;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.SessionsExamen;

public class DetecterNouveauxCandidatsHandlerTests
{
    private static (DetecterNouveauxCandidatsHandler Handler, Mock<ISessionExamenRepository> Sessions) CreerHandler(
        SessionExamen? session, IReadOnlyList<CandidatExamen>? candidatsExistants = null,
        IReadOnlyList<Inscription>? inscriptions = null, IReadOnlyList<Eleve>? eleves = null)
    {
        var etablissementId = session?.EtablissementId ?? Guid.NewGuid();
        var sessionId = session?.Id ?? Guid.NewGuid();

        var sessions = new Mock<ISessionExamenRepository>();
        sessions.Setup(s => s.ObtenirParIdAsync(sessionId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(session);

        var candidats = new Mock<ICandidatExamenRepository>();
        candidats.Setup(c => c.ObtenirParSessionAsync(sessionId, etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(candidatsExistants ?? []);

        var inscriptionsRepo = new Mock<IInscriptionRepository>();
        inscriptionsRepo.Setup(i => i.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(inscriptions ?? []);

        var elevesRepo = new Mock<IEleveRepository>();
        elevesRepo.Setup(e => e.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(eleves ?? []);

        var handler = new DetecterNouveauxCandidatsHandler(sessions.Object, candidats.Object, inscriptionsRepo.Object, elevesRepo.Object);
        return (handler, sessions);
    }

    [Fact]
    public async Task Handle_detecte_un_eleve_inscrit_dans_une_classe_deja_representee()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        var classeId = Guid.NewGuid();
        var eleveDejaCandidat = new Eleve(etablissementId, "M001", "Aïcha", "Moussa", DateTime.UtcNow.AddYears(-15), Guid.NewGuid());
        var eleveNonDetecte = new Eleve(etablissementId, "M002", "Fati", "Garba", DateTime.UtcNow.AddYears(-15), Guid.NewGuid());

        var candidatExistant = new CandidatExamen(etablissementId, session.Id, eleveDejaCandidat.Id, classeId);
        var inscriptions = new List<Inscription>
        {
            new(etablissementId, eleveDejaCandidat.Id, Guid.NewGuid(), classeId, TypeInscription.Nouvelle),
            new(etablissementId, eleveNonDetecte.Id, Guid.NewGuid(), classeId, TypeInscription.Nouvelle),
        };

        var (handler, _) = CreerHandler(
            session, candidatsExistants: [candidatExistant], inscriptions: inscriptions, eleves: [eleveDejaCandidat, eleveNonDetecte]);

        var resultat = await handler.Handle(new DetecterNouveauxCandidatsQuery(etablissementId, session.Id), CancellationToken.None);

        var detecte = Assert.Single(resultat);
        Assert.Equal(eleveNonDetecte.Id, detecte.EleveId);
        Assert.Equal(classeId, detecte.ClasseId);
    }

    [Fact]
    public async Task Handle_ne_detecte_rien_dans_une_classe_non_representee_dans_la_session()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        var classeRepresentee = Guid.NewGuid();
        var classeNonRepresentee = Guid.NewGuid();
        var eleveCandidat = new Eleve(etablissementId, "M001", "Aïcha", "Moussa", DateTime.UtcNow.AddYears(-15), Guid.NewGuid());
        var eleveAutreClasse = new Eleve(etablissementId, "M002", "Fati", "Garba", DateTime.UtcNow.AddYears(-15), Guid.NewGuid());

        var candidatExistant = new CandidatExamen(etablissementId, session.Id, eleveCandidat.Id, classeRepresentee);
        var inscriptions = new List<Inscription>
        {
            new(etablissementId, eleveAutreClasse.Id, Guid.NewGuid(), classeNonRepresentee, TypeInscription.Nouvelle),
        };

        var (handler, _) = CreerHandler(
            session, candidatsExistants: [candidatExistant], inscriptions: inscriptions, eleves: [eleveCandidat, eleveAutreClasse]);

        var resultat = await handler.Handle(new DetecterNouveauxCandidatsQuery(etablissementId, session.Id), CancellationToken.None);

        Assert.Empty(resultat);
    }

    [Fact]
    public async Task Handle_renvoie_vide_si_la_session_est_deja_transmise()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        session.Exporter(DateTime.UtcNow);
        var (handler, _) = CreerHandler(session);

        var resultat = await handler.Handle(new DetecterNouveauxCandidatsQuery(etablissementId, session.Id), CancellationToken.None);

        Assert.Empty(resultat);
    }

    [Fact]
    public async Task Handle_renvoie_vide_si_session_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var sessions = new Mock<ISessionExamenRepository>();
        sessions.Setup(s => s.ObtenirParIdAsync(sessionId, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((SessionExamen?)null);
        var candidats = new Mock<ICandidatExamenRepository>();
        var inscriptionsRepo = new Mock<IInscriptionRepository>();
        var elevesRepo = new Mock<IEleveRepository>();

        var handler = new DetecterNouveauxCandidatsHandler(sessions.Object, candidats.Object, inscriptionsRepo.Object, elevesRepo.Object);

        var resultat = await handler.Handle(new DetecterNouveauxCandidatsQuery(etablissementId, sessionId), CancellationToken.None);

        Assert.Empty(resultat);
    }
}
