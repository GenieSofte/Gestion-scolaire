using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalCoefficientMatiereRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localcoefficient-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_uniquement_les_coefficients_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalCoefficientMatiereRepository(contexte);
            var coefficient = new CoefficientMatiere(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 4m);
            repository.Ajouter(coefficient);
            repository.Ajouter(new CoefficientMatiere(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 2m));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var coefficients = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            var trouve = Assert.Single(coefficients);
            Assert.Equal(coefficient.Id, trouve.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
