using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalPaiementRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localpaiement-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_uniquement_les_paiements_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalPaiementRepository(contexte);
            var paiement = new Paiement(etablissementId, Guid.NewGuid(), Guid.NewGuid(), 15000m, DateTime.UtcNow, Guid.NewGuid(), null, null);
            repository.Ajouter(paiement);
            repository.Ajouter(new Paiement(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 5000m, DateTime.UtcNow, Guid.NewGuid(), null, null));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var paiements = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            var recu = Assert.Single(paiements);
            Assert.Equal(paiement.Id, recu.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
