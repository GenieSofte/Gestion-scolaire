using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Etablissements.Queries.ObtenirEtablissement;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Etablissements;

public class ObtenirEtablissementHandlerTests
{
    [Fact]
    public async Task Handle_renvoie_le_dto_de_letablissement()
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Public);
        var repo = new Mock<IEtablissementRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(etablissement.Id, It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);
        var handler = new ObtenirEtablissementHandler(repo.Object);

        var dto = await handler.Handle(new ObtenirEtablissementQuery(etablissement.Id), CancellationToken.None);

        Assert.Equal(etablissement.Id, dto.Id);
        Assert.Equal("Complexe Scolaire Le Sahel", dto.Nom);
        Assert.Equal(Secteur.Public, dto.Secteur);
    }

    [Fact]
    public async Task Handle_leve_RessourceReferenceeIntrouvableException_si_letablissement_est_introuvable()
    {
        var repo = new Mock<IEtablissementRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Etablissement?)null);
        var handler = new ObtenirEtablissementHandler(repo.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new ObtenirEtablissementQuery(Guid.NewGuid()), CancellationToken.None));
    }
}
