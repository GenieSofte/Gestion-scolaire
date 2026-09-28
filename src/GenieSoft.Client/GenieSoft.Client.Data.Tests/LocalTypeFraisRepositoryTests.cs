using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalTypeFraisRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localtypefrais-{Guid.NewGuid()}.db");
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
            var repository = new LocalTypeFraisRepository(contexte);
            repository.Ajouter(new TypeFrais("Scolarité", "SCOL-TEST", obligatoire: true, recurrent: true, montantDefaut: null, systeme: true, etablissementId: null));
            repository.Ajouter(new TypeFrais("Cantine", "CANT-TEST", obligatoire: false, recurrent: true, montantDefaut: 5000m, systeme: false, etablissementId));
            repository.Ajouter(new TypeFrais("D'un autre établissement", "AUTRE-TEST", obligatoire: false, recurrent: false, montantDefaut: null, systeme: false, Guid.NewGuid()));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var types = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            Assert.Equal(2, types.Count(t => t.Code is "SCOL-TEST" or "CANT-TEST"));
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
            var repository = new LocalTypeFraisRepository(contexte);
            var type = new TypeFrais("Transport", "TRANS-TEST", obligatoire: false, recurrent: true, montantDefaut: null, systeme: true, etablissementId: null);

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
