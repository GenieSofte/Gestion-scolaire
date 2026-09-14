using GenieSoft.Application.SynthesesFinancieres.Queries.ObtenirSynthesesFinancieres;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.SynthesesFinancieres;

public class ObtenirSynthesesFinancieresHandlerTests
{
    [Fact]
    public async Task Handle_retourne_les_syntheses_de_letablissement()
    {
        var etablissementId = Guid.NewGuid();
        var synthese = new SyntheseFinanciereEleve(etablissementId, Guid.NewGuid(), 50000m, 20000m, 30000m, StatutPaiementEleve.Partiel);
        var repo = new Mock<ISyntheseFinanciereEleveRepository>();
        repo.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<SyntheseFinanciereEleve> { synthese });
        var handler = new ObtenirSynthesesFinancieresHandler(repo.Object);

        var resultat = await handler.Handle(new ObtenirSynthesesFinancieresQuery(etablissementId), CancellationToken.None);

        var dto = Assert.Single(resultat);
        Assert.Equal(synthese.EleveId, dto.EleveId);
        Assert.Equal(30000m, dto.SoldeRestant);
        Assert.Equal(StatutPaiementEleve.Partiel, dto.StatutPaiement);
    }
}
