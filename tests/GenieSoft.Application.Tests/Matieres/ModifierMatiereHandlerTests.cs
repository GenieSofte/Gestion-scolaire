using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Matieres.Commands.ModifierMatiere;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Matieres;

public class ModifierMatiereHandlerTests
{
    [Fact]
    public async Task Handle_modifie_la_matiere_existante()
    {
        var etablissementId = Guid.NewGuid();
        var matiere = new Matiere(etablissementId, "Mathématiques", "MATH");
        var repo = new Mock<IMatiereRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(matiere.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(matiere);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierMatiereHandler(repo.Object, horloge.Object, uow.Object);

        await handler.Handle(new ModifierMatiereCommand(etablissementId, matiere.Id, "Mathématiques appliquées", "MATHA"), CancellationToken.None);

        Assert.Equal("Mathématiques appliquées", matiere.Nom);
        Assert.Equal("MATHA", matiere.Code);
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
        var handler = new ModifierMatiereHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ModifierMatiereCommand(etablissementId, Guid.NewGuid(), "Mathématiques", "MATH"), CancellationToken.None));
    }
}
