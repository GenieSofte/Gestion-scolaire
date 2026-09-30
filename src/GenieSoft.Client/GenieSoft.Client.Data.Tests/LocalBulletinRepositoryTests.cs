using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalBulletinRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localbulletin-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_uniquement_les_bulletins_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalBulletinRepository(contexte);
            var bulletin = new Bulletin(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, StatutBulletin.Genere, null);
            repository.Ajouter(bulletin);
            repository.Ajouter(new Bulletin(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, StatutBulletin.Genere, null));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var bulletins = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            var trouve = Assert.Single(bulletins);
            Assert.Equal(bulletin.Id, trouve.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirParIdAsync_retourne_null_pour_un_etablissement_different()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalBulletinRepository(contexte);
            var bulletin = new Bulletin(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, StatutBulletin.Genere, null);
            repository.Ajouter(bulletin);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var trouve = await repository.ObtenirParIdAsync(bulletin.Id, Guid.NewGuid(), TestContext.Current.CancellationToken);

            Assert.Null(trouve);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
