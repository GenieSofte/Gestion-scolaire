using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalEleveTuteurRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localelevetuteur-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_uniquement_les_relations_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalEleveTuteurRepository(contexte);
            var relation = new EleveTuteur(etablissementId, Guid.NewGuid(), Guid.NewGuid(), contactUrgence: true, ordrePriorite: 1);
            repository.Ajouter(relation);
            repository.Ajouter(new EleveTuteur(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var relations = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            var trouvee = Assert.Single(relations);
            Assert.Equal(relation.Id, trouvee.Id);
            Assert.True(trouvee.ContactUrgence);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
