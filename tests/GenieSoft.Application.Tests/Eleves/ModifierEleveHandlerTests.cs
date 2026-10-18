using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Eleves.Commands.ModifierEleve;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Eleves;

/// <summary>Couvre Lieu de naissance/Établissement précédent/Photo, ajoutés à
/// ModifierEleveCommand le 2026-10-02 (RAPPORT.md §39.16) — jusqu'alors
/// capturés une seule fois à la création, jamais corrigeables.</summary>
public class ModifierEleveHandlerTests
{
    [Fact]
    public async Task Handle_modifie_lidentite_complete_de_leleve_existant()
    {
        var etablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var eleve = new Eleve(etablissementId, "MAT-001", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutId, "F");
        var repo = new Mock<IEleveRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(eleve.Id, etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(eleve);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierEleveHandler(repo.Object, horloge.Object, uow.Object);

        await handler.Handle(
            new ModifierEleveCommand(
                etablissementId, eleve.Id, "Fatima", "Souleymane", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), "F",
                "Niamey", "École primaire de Lamordé", "a1b2c3.jpg", "Quartier Boukoki, Niamey"),
            CancellationToken.None);

        Assert.Equal("Souleymane", eleve.Nom);
        Assert.Equal("Quartier Boukoki, Niamey", eleve.Adresse);
        Assert.Equal("Niamey", eleve.LieuNaissance);
        Assert.Equal("École primaire de Lamordé", eleve.EtablissementPrecedent);
        Assert.Equal("a1b2c3.jpg", eleve.PhotoNomFichier);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_une_exception_si_leleve_est_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var repo = new Mock<IEleveRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Eleve?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierEleveHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new ModifierEleveCommand(etablissementId, Guid.NewGuid(), "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), "F"),
            CancellationToken.None));
    }
}
