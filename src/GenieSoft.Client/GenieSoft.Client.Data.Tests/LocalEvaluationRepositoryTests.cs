using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalEvaluationRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localevaluation-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirToutesAsync_retourne_l_evaluation_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalEvaluationRepository(contexte);
            var evaluation = new Evaluation(
                etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                "Devoir surveillé n°1", new DateTime(2025, 10, 15), noteMaximale: 20m, coefficient: 2m);

            repository.Ajouter(evaluation);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var evaluations = await repository.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Single(evaluations);
            Assert.Equal("Devoir surveillé n°1", evaluations[0].Nom);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirParIdAsync_retourne_null_si_absent()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalEvaluationRepository(contexte);
            var evaluation = await repository.ObtenirParIdAsync(Guid.NewGuid(), Guid.NewGuid(), TestContext.Current.CancellationToken);
            Assert.Null(evaluation);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
