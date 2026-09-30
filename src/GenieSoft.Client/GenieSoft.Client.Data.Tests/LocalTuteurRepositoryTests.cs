using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalTuteurRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localtuteur-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_uniquement_les_tuteurs_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalTuteurRepository(contexte);
            var tuteur = new Tuteur(etablissementId, "Issoufou", "Moussa", "90000000");
            repository.Ajouter(tuteur);
            repository.Ajouter(new Tuteur(Guid.NewGuid(), "Aïcha", "Moussa", "91000000"));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var tuteurs = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            var trouve = Assert.Single(tuteurs);
            Assert.Equal(tuteur.Id, trouve.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
