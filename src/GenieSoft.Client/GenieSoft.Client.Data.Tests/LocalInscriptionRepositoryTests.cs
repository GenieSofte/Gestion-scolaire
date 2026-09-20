using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalInscriptionRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localinscription-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirToutesAsync_retourne_l_inscription_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalInscriptionRepository(contexte);
            var inscription = new Inscription(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), TypeInscription.Nouvelle);

            repository.Ajouter(inscription);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var inscriptions = await repository.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Single(inscriptions);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
