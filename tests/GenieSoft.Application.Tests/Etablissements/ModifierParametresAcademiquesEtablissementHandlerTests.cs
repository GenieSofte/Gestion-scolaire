using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Etablissements.Commands.ModifierParametresAcademiquesEtablissement;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Etablissements;

public class ModifierParametresAcademiquesEtablissementHandlerTests
{
    [Fact]
    public async Task Handle_modifie_les_parametres_academiques()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Public);
        var repo = new Mock<IEtablissementRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(etablissement.Id, It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(DateTime.UtcNow);
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierParametresAcademiquesEtablissementHandler(repo.Object, horloge.Object, uow.Object);

        await handler.Handle(
            new ModifierParametresAcademiquesEtablissementCommand(etablissement.Id, 12m, 7, 45, false, false),
            CancellationToken.None);

        Assert.Equal(12m, etablissement.SeuilMoyennePassage);
        Assert.Equal(7, etablissement.DelaiJustificationAbsenceJours);
        Assert.Equal(45, etablissement.CapaciteMaxClasse);
        Assert.False(etablissement.BlocageBulletinSiImpaye);
        Assert.False(etablissement.GenerationMatriculeAutomatique);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_letablissement_est_introuvable()
    {
        var repo = new Mock<IEtablissementRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Etablissement?)null);
        var horloge = new Mock<IDateTimeProvider>();
        var uow = new Mock<IUnitOfWork>();
        var handler = new ModifierParametresAcademiquesEtablissementHandler(repo.Object, horloge.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(
            new ModifierParametresAcademiquesEtablissementCommand(Guid.NewGuid(), 10m, 5, 60, true, true),
            CancellationToken.None));
    }
}
