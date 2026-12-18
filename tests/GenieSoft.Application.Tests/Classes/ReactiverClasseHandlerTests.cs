using GenieSoft.Application.Classes.Commands.ReactiverClasse;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Classes;

public class ReactiverClasseHandlerTests
{
    [Fact]
    public async Task Handle_reactive_une_classe_archivee()
    {
        var etablissementId = Guid.NewGuid();
        var classe = new Classe(etablissementId, "6ème A", Guid.NewGuid(), Guid.NewGuid(), Cycle.College, TypeEnseignement.General);
        classe.MarquerSupprime(Guid.NewGuid(), DateTime.UtcNow.AddDays(-1));
        var repo = new Mock<IClasseRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(classe.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(classe);
        repo.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync([classe]);
        var maintenant = DateTime.UtcNow;
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(maintenant);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ReactiverClasseHandler(repo.Object, horloge.Object, uow.Object);

        await handler.Handle(new ReactiverClasseCommand(etablissementId, classe.Id), CancellationToken.None);

        Assert.False(classe.EstSupprime);
        Assert.Null(classe.SupprimeParId);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_une_exception_si_la_classe_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<IClasseRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Classe?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ReactiverClasseHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ReactiverClasseCommand(etablissementId, Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_de_reactiver_une_classe_dont_le_nom_a_ete_repris_dans_l_annee()
    {
        var etablissementId = Guid.NewGuid();
        var annee = Guid.NewGuid();
        var archivee = new Classe(etablissementId, "6ème A", Guid.NewGuid(), annee, Cycle.College, TypeEnseignement.General);
        archivee.MarquerSupprime(Guid.NewGuid(), DateTime.UtcNow.AddDays(-1));
        var reprise = new Classe(etablissementId, "6e A", Guid.NewGuid(), annee, Cycle.College, TypeEnseignement.General);
        var repo = new Mock<IClasseRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(archivee.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(archivee);
        repo.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync([archivee, reprise]);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ReactiverClasseHandler(repo.Object, new Mock<IDateTimeProvider>().Object, uow.Object);

        var ex = await Assert.ThrowsAsync<ErreurValidationException>(() =>
            handler.Handle(new ReactiverClasseCommand(etablissementId, archivee.Id), CancellationToken.None));

        Assert.Equal("Une classe « 6e A » existe déjà dans cette année scolaire : « 6ème A » est le même nom écrit autrement, et deux classes ne peuvent pas porter le même nom.", Assert.Single(ex.Erreurs));
        Assert.True(archivee.EstSupprime);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
