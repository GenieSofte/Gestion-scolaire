using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.SessionsExamen.Commands.ExporterListeCandidats;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.SessionsExamen;

public class ExporterListeCandidatsHandlerTests
{
    [Fact]
    public async Task Handle_fait_passer_la_session_a_transmise()
    {
        var etablissementId = Guid.NewGuid();
        var session = new SessionExamen(etablissementId, TypeExamen.Bepc, Guid.NewGuid());
        var sessions = new Mock<ISessionExamenRepository>();
        sessions.Setup(s => s.ObtenirParIdAsync(session.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(session);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();

        var handler = new ExporterListeCandidatsHandler(sessions.Object, horloge.Object, uow.Object);
        await handler.Handle(new ExporterListeCandidatsCommand(etablissementId, session.Id), CancellationToken.None);

        Assert.Equal(EtapeSessionExamen.Transmise, session.Etape);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_session_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var sessions = new Mock<ISessionExamenRepository>();
        sessions.Setup(s => s.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((SessionExamen?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();

        var handler = new ExporterListeCandidatsHandler(sessions.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(
            () => handler.Handle(new ExporterListeCandidatsCommand(etablissementId, Guid.NewGuid()), CancellationToken.None));
    }
}
