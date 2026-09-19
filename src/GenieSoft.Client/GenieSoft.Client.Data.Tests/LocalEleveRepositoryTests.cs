using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalEleveRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localeleve-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirTousAsync_retourne_l_eleve_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalEleveRepository(contexte);
            var eleve = new Eleve(etablissementId, "NE-TEST-0001", "Aminata", "Souleymane", new DateTime(2012, 3, 12), Guid.NewGuid());

            repository.Ajouter(eleve);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var eleves = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Single(eleves);
            Assert.Equal("Aminata", eleves[0].Prenom);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirTousAsync_ne_retourne_pas_les_eleves_d_un_autre_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalEleveRepository(contexte);
            repository.Ajouter(new Eleve(Guid.NewGuid(), "NE-TEST-0002", "Autre", "Élève", new DateTime(2011, 1, 1), Guid.NewGuid()));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var eleves = await repository.ObtenirTousAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);
            Assert.Empty(eleves);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirParIdAsync_retourne_null_si_absent()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalEleveRepository(contexte);
            var eleve = await repository.ObtenirParIdAsync(Guid.NewGuid(), Guid.NewGuid(), TestContext.Current.CancellationToken);
            Assert.Null(eleve);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
