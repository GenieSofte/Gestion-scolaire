using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalAppareilRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localappareil-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirParIdAsync_retrouve_l_appareil()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalAppareilRepository(contexte);
            var appareil = new Appareil(etablissementId, "Poste secrétariat", "Desktop");

            repository.Ajouter(appareil);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var trouve = await repository.ObtenirParIdAsync(appareil.Id, etablissementId, TestContext.Current.CancellationToken);
            Assert.NotNull(trouve);
            Assert.Equal(appareil.Id, trouve!.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirTousAsync_filtre_par_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementA = Guid.NewGuid();
            var etablissementB = Guid.NewGuid();
            var repository = new LocalAppareilRepository(contexte);
            repository.Ajouter(new Appareil(etablissementA, "Poste A", "Desktop"));
            repository.Ajouter(new Appareil(etablissementB, "Poste B", "Portable"));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var resultat = await repository.ObtenirTousAsync(etablissementA, TestContext.Current.CancellationToken);
            Assert.Single(resultat);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
