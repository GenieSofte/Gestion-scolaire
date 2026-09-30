using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Etablissements.Commands.ModifierIdentiteEtablissement;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Etablissements;

public class ModifierIdentiteEtablissementHandlerTests
{
    [Fact]
    public async Task Handle_modifie_lidentite_sans_toucher_au_secteur()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Public);
        var repo = new Mock<IEtablissementRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(etablissement.Id, It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierIdentiteEtablissementHandler(repo.Object, horloge.Object, uow.Object);

        await handler.Handle(
            new ModifierIdentiteEtablissementCommand(
                etablissement.Id, "CS Le Sahel — Site Niamey", "Niamey", "Niamey", "+22790000000", "contact@sahel.ne",
                "https://cdn.example/logo.png", "Amadou Sahel", "Directeur", "AG-2026-001"),
            CancellationToken.None);

        Assert.Equal("CS Le Sahel — Site Niamey", etablissement.Nom);
        Assert.Equal("AG-2026-001", etablissement.NumeroAgrement);
        Assert.Equal(Secteur.Public, etablissement.Secteur);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_de_changer_un_numero_dagrement_deja_defini()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Public);
        etablissement.ModifierIdentite("Complexe Scolaire Le Sahel", null, null, null, null, null, null, null, "AG-2026-001", DateTime.UtcNow);
        var repo = new Mock<IEtablissementRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(etablissement.Id, It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierIdentiteEtablissementHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new ModifierIdentiteEtablissementCommand(
                etablissement.Id, "Complexe Scolaire Le Sahel", null, null, null, null, null, null, null, "AG-2027-999"),
            CancellationToken.None));

        Assert.Equal("AG-2026-001", etablissement.NumeroAgrement);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_letablissement_est_introuvable()
    {
        var repo = new Mock<IEtablissementRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Etablissement?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierIdentiteEtablissementHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new ModifierIdentiteEtablissementCommand(Guid.NewGuid(), "Nom", null, null, null, null, null, null, null, null),
            CancellationToken.None));
    }
}
