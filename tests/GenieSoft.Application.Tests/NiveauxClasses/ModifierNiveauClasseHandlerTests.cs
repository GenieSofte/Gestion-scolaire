using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.NiveauxClasses.Commands.ModifierNiveauClasse;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.NiveauxClasses;

public class ModifierNiveauClasseHandlerTests
{
    [Fact]
    public async Task Handle_modifie_le_niveau_de_classe_existant()
    {
        var etablissementId = Guid.NewGuid();
        var niveau = new NiveauClasse(etablissementId, "6ème", Cycle.College);
        var repo = new Mock<INiveauClasseRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(niveau.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(niveau);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierNiveauClasseHandler(repo.Object, horloge.Object, uow.Object);

        await handler.Handle(new ModifierNiveauClasseCommand(etablissementId, niveau.Id, "Sixième", null), CancellationToken.None);

        Assert.Equal("Sixième", niveau.Nom);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_met_a_jour_le_type_examen_associe()
    {
        var etablissementId = Guid.NewGuid();
        var niveau = new NiveauClasse(etablissementId, "3ème", Cycle.College);
        var repo = new Mock<INiveauClasseRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(niveau.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(niveau);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierNiveauClasseHandler(repo.Object, horloge.Object, uow.Object);

        await handler.Handle(new ModifierNiveauClasseCommand(etablissementId, niveau.Id, "3ème", TypeExamen.Bepc), CancellationToken.None);

        Assert.Equal(TypeExamen.Bepc, niveau.TypeExamenAssocie);
    }

    [Fact]
    public async Task Handle_leve_une_exception_si_le_niveau_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<INiveauClasseRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((NiveauClasse?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierNiveauClasseHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ModifierNiveauClasseCommand(etablissementId, Guid.NewGuid(), "6ème", null), CancellationToken.None));
    }
}
