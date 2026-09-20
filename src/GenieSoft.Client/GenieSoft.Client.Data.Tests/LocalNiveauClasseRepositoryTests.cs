using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalNiveauClasseRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localniveauclasse-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirTousAsync_retourne_le_niveau_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalNiveauClasseRepository(contexte);
            var niveau = new NiveauClasse(etablissementId, "6ème-Test", Cycle.College);

            repository.Ajouter(niveau);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var niveaux = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Single(niveaux);
            Assert.Equal("6ème-Test", niveaux[0].Nom);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
