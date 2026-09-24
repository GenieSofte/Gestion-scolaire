using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalTypeFiliereRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localtypefiliere-{Guid.NewGuid()}.db");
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
            var repository = new LocalTypeFiliereRepository(contexte);
            repository.Ajouter(new TypeFiliere("CET-TEST", "Collège d'enseignement technique", systeme: true, etablissementId: null));
            repository.Ajouter(new TypeFiliere("BTS-TEST", "Brevet de technicien supérieur", systeme: false, etablissementId));
            repository.Ajouter(new TypeFiliere("AUTRE-TEST", "D'un autre établissement", systeme: false, Guid.NewGuid()));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var types = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            Assert.Equal(2, types.Count(t => t.Code is "CET-TEST" or "BTS-TEST"));
            Assert.DoesNotContain(types, t => t.Code == "AUTRE-TEST");
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirParIdAsync_retrouve_le_type()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalTypeFiliereRepository(contexte);
            var type = new TypeFiliere("LET-TEST", "Lycée d'enseignement technique", systeme: true, etablissementId: null);

            repository.Ajouter(type);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var trouve = await repository.ObtenirParIdAsync(type.Id, TestContext.Current.CancellationToken);
            Assert.NotNull(trouve);
            Assert.Equal(type.Id, trouve!.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
