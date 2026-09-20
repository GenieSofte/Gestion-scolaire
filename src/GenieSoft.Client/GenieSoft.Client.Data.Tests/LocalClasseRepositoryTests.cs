using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalClasseRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localclasse-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirToutesAsync_retourne_la_classe_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalClasseRepository(contexte);
            var classe = new Classe(etablissementId, "6A-Test", Guid.NewGuid(), Guid.NewGuid(), Cycle.College, TypeEnseignement.General);

            repository.Ajouter(classe);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var classes = await repository.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Single(classes);
            Assert.Equal("6A-Test", classes[0].Nom);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
