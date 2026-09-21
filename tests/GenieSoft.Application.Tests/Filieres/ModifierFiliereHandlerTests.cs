using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Filieres.Commands.ModifierFiliere;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Filieres;

public class ModifierFiliereHandlerTests
{
    [Fact]
    public async Task Handle_modifie_la_filiere_existante()
    {
        var etablissementId = Guid.NewGuid();
        var filiere = new Filiere(etablissementId, "Série C", Guid.NewGuid());
        var repo = new Mock<IFiliereRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(filiere.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(filiere);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierFiliereHandler(repo.Object, horloge.Object, uow.Object);

        await handler.Handle(new ModifierFiliereCommand(etablissementId, filiere.Id, "Série C - Terminale"), CancellationToken.None);

        Assert.Equal("Série C - Terminale", filiere.Nom);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_une_exception_si_la_filiere_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<IFiliereRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Filiere?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierFiliereHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ModifierFiliereCommand(etablissementId, Guid.NewGuid(), "Série C"), CancellationToken.None));
    }
}
