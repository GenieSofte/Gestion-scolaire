using GenieSoft.Application.Stages.Queries.ObtenirStages;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Stages;

public class ObtenirStagesHandlerTests
{
    private static Stage NouveauStage(Guid etablissementId, Guid eleveId, Guid classeId, Guid anneeScolaireId) => new(
        etablissementId, eleveId, classeId, anneeScolaireId,
        "Entreprise", null, "Thème", Guid.NewGuid(), "Maître", null, null,
        new DateTime(2026, 3, 1), new DateTime(2026, 3, 29));

    [Fact]
    public async Task Handle_retourne_tous_les_stages_sans_filtre()
    {
        var etablissementId = Guid.NewGuid();
        var stage1 = NouveauStage(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var stage2 = NouveauStage(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        var stages = new Mock<IStageRepository>();
        stages.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { stage1, stage2 });
        var handler = new ObtenirStagesHandler(stages.Object);

        var resultat = await handler.Handle(new ObtenirStagesQuery(etablissementId, null, null, null), CancellationToken.None);

        Assert.Equal(2, resultat.Count);
    }

    [Fact]
    public async Task Handle_filtre_par_eleve_quand_precise()
    {
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var stageCible = NouveauStage(etablissementId, eleveId, Guid.NewGuid(), Guid.NewGuid());
        var stageAutre = NouveauStage(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        var stages = new Mock<IStageRepository>();
        stages.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { stageCible, stageAutre });
        var handler = new ObtenirStagesHandler(stages.Object);

        var resultat = await handler.Handle(new ObtenirStagesQuery(etablissementId, eleveId, null, null), CancellationToken.None);

        Assert.Single(resultat);
        Assert.Equal(stageCible.Id, resultat[0].Id);
    }
}
