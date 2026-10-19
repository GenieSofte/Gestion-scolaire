using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Matieres.Commands.ReactiverMatiere;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Matieres;

/// <summary>Couvre le Point 10.1 de l'audit (PLAN/RECOMMANDATIONS.md, 2026-10-19) :
/// jusqu'ici, aucune réactivation n'existait pour Matière à aucun niveau (Application,
/// Api, Client) — l'archivage était conçu comme une suppression logique définitive.</summary>
public class ReactiverMatiereHandlerTests
{
    [Fact]
    public async Task Handle_reactive_la_matiere_archivee()
    {
        var etablissementId = Guid.NewGuid();
        var matiere = new Matiere(etablissementId, "Mathématiques", "MATH");
        matiere.MarquerSupprime(null, DateTime.UtcNow);
        var repo = new Mock<IMatiereRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(matiere.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(matiere);
        var maintenant = DateTime.UtcNow;
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(maintenant);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ReactiverMatiereHandler(repo.Object, horloge.Object, uow.Object);

        await handler.Handle(new ReactiverMatiereCommand(etablissementId, matiere.Id), CancellationToken.None);

        Assert.False(matiere.EstSupprime);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_une_exception_si_la_matiere_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<IMatiereRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Matiere?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ReactiverMatiereHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ReactiverMatiereCommand(etablissementId, Guid.NewGuid()), CancellationToken.None));
    }
}
