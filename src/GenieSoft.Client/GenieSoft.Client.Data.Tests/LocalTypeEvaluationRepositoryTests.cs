using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalTypeEvaluationRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localtypeevaluation-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_les_types_systeme_et_ceux_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalTypeEvaluationRepository(contexte);
            repository.Ajouter(new TypeEvaluation("DEVOIR-TEST", "Devoir", systeme: true, etablissementId: null));
            repository.Ajouter(new TypeEvaluation("ORAL-TEST", "Oral", systeme: false, etablissementId));
            repository.Ajouter(new TypeEvaluation("AUTRE-TEST", "D'un autre établissement", systeme: false, Guid.NewGuid()));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var types = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            Assert.Equal(2, types.Count(t => t.Code is "DEVOIR-TEST" or "ORAL-TEST"));
            Assert.DoesNotContain(types, t => t.Code == "AUTRE-TEST");
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
