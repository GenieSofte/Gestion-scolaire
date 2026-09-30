using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalLigneBulletinRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-locallignebulletin-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_uniquement_les_lignes_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalLigneBulletinRepository(contexte);
            var ligne = new LigneBulletin(etablissementId, Guid.NewGuid(), Guid.NewGuid(), "Mathématiques", 4m, "M. Issoufou", 14.5m, 12.3m, 2);
            repository.Ajouter(ligne);
            repository.Ajouter(new LigneBulletin(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Physique", 3m, null, 10m, 9m, 5));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var lignes = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            var trouvee = Assert.Single(lignes);
            Assert.Equal(ligne.Id, trouvee.Id);
            Assert.Equal("Mathématiques", trouvee.NomMatiere);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
