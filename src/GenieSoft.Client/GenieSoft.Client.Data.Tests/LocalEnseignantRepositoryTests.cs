using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalEnseignantRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localenseignant-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirTousAsync_retourne_l_enseignant_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalEnseignantRepository(contexte);
            var enseignant = new Enseignant(etablissementId, "Fatouma", "Alassane", Guid.NewGuid());

            repository.Ajouter(enseignant);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var enseignants = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Single(enseignants);
            Assert.Equal("Fatouma", enseignants[0].Prenom);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirTousAsync_ne_retourne_pas_les_enseignants_d_un_autre_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalEnseignantRepository(contexte);
            repository.Ajouter(new Enseignant(Guid.NewGuid(), "Autre", "Enseignant", Guid.NewGuid()));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var enseignants = await repository.ObtenirTousAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);
            Assert.Empty(enseignants);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
