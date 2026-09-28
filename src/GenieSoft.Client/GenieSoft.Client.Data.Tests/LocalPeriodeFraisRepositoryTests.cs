using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalPeriodeFraisRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localperiodefrais-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_les_periodes_systeme_et_celles_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalPeriodeFraisRepository(contexte);
            repository.Ajouter(new PeriodeFrais("T1-TEST", "Trimestre 1", systeme: true, etablissementId: null));
            repository.Ajouter(new PeriodeFrais("T2-TEST", "Trimestre 2", systeme: false, etablissementId));
            repository.Ajouter(new PeriodeFrais("AUTRE-TEST", "D'un autre établissement", systeme: false, Guid.NewGuid()));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var periodes = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            Assert.Equal(2, periodes.Count(p => p.Code is "T1-TEST" or "T2-TEST"));
            Assert.DoesNotContain(periodes, p => p.Code == "AUTRE-TEST");
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirParIdAsync_retrouve_la_periode()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalPeriodeFraisRepository(contexte);
            var periode = new PeriodeFrais("T3-TEST", "Trimestre 3", systeme: true, etablissementId: null);

            repository.Ajouter(periode);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var trouvee = await repository.ObtenirParIdAsync(periode.Id, TestContext.Current.CancellationToken);
            Assert.NotNull(trouvee);
            Assert.Equal(periode.Id, trouvee!.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
