using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalEcheancierRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localecheancier-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_uniquement_les_echeanciers_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var eleveId = Guid.NewGuid();
            var repository = new LocalEcheancierRepository(contexte);
            var echeancier = new Echeancier(etablissementId, eleveId, Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, new DateTime(2026, 10, 1));
            repository.Ajouter(echeancier);
            repository.Ajouter(new Echeancier(Guid.NewGuid(), eleveId, Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 30000m, null));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var echeanciers = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            var recu = Assert.Single(echeanciers);
            Assert.Equal(echeancier.Id, recu.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirParIdAsync_retourne_null_si_l_echeancier_appartient_a_un_autre_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalEcheancierRepository(contexte);
            var echeancier = new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null);
            repository.Ajouter(echeancier);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var recu = await repository.ObtenirParIdAsync(echeancier.Id, Guid.NewGuid(), TestContext.Current.CancellationToken);

            Assert.Null(recu);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
