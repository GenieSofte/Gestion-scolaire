using GenieSoft.Application.AnneesScolaires.Commands.ModifierAnneeScolaire;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.AnneesScolaires;

public class ModifierAnneeScolaireHandlerTests
{
    [Fact]
    public async Task Handle_modifie_l_annee_scolaire_existante()
    {
        var etablissementId = Guid.NewGuid();
        var annee = new AnneeScolaire(etablissementId, "2026-2027",
            new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc));
        var repo = new Mock<IAnneeScolaireRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(annee.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(annee);
        repo.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync([annee]);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierAnneeScolaireHandler(repo.Object, horloge.Object, uow.Object);

        var nouveauDebut = new DateTime(2026, 9, 15, 0, 0, 0, DateTimeKind.Utc);
        var nouveauFin = new DateTime(2027, 7, 15, 0, 0, 0, DateTimeKind.Utc);
        await handler.Handle(new ModifierAnneeScolaireCommand(etablissementId, annee.Id, "2026-2027 (révisée)", nouveauDebut, nouveauFin), CancellationToken.None);

        Assert.Equal("2026-2027 (révisée)", annee.Libelle);
        Assert.Equal(nouveauDebut, annee.DateDebut);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_une_exception_si_l_annee_scolaire_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<IAnneeScolaireRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((AnneeScolaire?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierAnneeScolaireHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ModifierAnneeScolaireCommand(etablissementId, Guid.NewGuid(), "2026-2027",
                new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc)), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_de_renommer_une_annee_comme_une_autre()
    {
        var etablissementId = Guid.NewGuid();
        var autre = new AnneeScolaire(etablissementId, "2025-2026",
            new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 6, 30, 0, 0, 0, DateTimeKind.Utc));
        var annee = new AnneeScolaire(etablissementId, "2026-2027",
            new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc));
        var repo = new Mock<IAnneeScolaireRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(annee.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(annee);
        repo.Setup(r => r.ObtenirToutesAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync([autre, annee]);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierAnneeScolaireHandler(repo.Object, new Mock<IDateTimeProvider>().Object, uow.Object);

        var erreur = await Assert.ThrowsAsync<GenieSoft.Domain.Exceptions.DomainException>(() => handler.Handle(new ModifierAnneeScolaireCommand(
            etablissementId, annee.Id, "2025-2026", annee.DateDebut, annee.DateFin), CancellationToken.None));

        Assert.Equal("Une année nommée 2025-2026 existe déjà.", erreur.Message);
        Assert.Equal("2026-2027", annee.Libelle);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
