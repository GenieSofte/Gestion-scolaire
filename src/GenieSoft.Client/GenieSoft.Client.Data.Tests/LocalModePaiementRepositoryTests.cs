using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalModePaiementRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localmodepaiement-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_les_modes_systeme_et_ceux_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalModePaiementRepository(contexte);
            repository.Ajouter(new ModePaiement("ESPECES-TEST", "Espèces", systeme: true, etablissementId: null));
            repository.Ajouter(new ModePaiement("MOBILE-TEST", "Mobile Money", systeme: false, etablissementId));
            repository.Ajouter(new ModePaiement("AUTRE-TEST", "D'un autre établissement", systeme: false, Guid.NewGuid()));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var modes = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            Assert.Equal(2, modes.Count(m => m.Code is "ESPECES-TEST" or "MOBILE-TEST"));
            Assert.DoesNotContain(modes, m => m.Code == "AUTRE-TEST");
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
