using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalFiliereRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localfiliere-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirParIdAsync_retrouve_la_filiere()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalFiliereRepository(contexte);
            var filiere = new Filiere(etablissementId, "Sciences économiques", Guid.NewGuid());

            repository.Ajouter(filiere);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var trouvee = await repository.ObtenirParIdAsync(filiere.Id, etablissementId, TestContext.Current.CancellationToken);
            Assert.NotNull(trouvee);
            Assert.Equal(filiere.Id, trouvee!.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirToutesAsync_filtre_par_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementA = Guid.NewGuid();
            var etablissementB = Guid.NewGuid();
            var repository = new LocalFiliereRepository(contexte);
            repository.Ajouter(new Filiere(etablissementA, "Filière A", Guid.NewGuid()));
            repository.Ajouter(new Filiere(etablissementB, "Filière B", Guid.NewGuid()));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var resultat = await repository.ObtenirToutesAsync(etablissementA, TestContext.Current.CancellationToken);
            Assert.Single(resultat);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task Une_filiere_archivee_n_est_retournee_ni_par_ObtenirParIdAsync_ni_par_ObtenirToutesAsync()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalFiliereRepository(contexte);
            var filiere = new Filiere(etablissementId, "Sciences économiques", Guid.NewGuid());

            repository.Ajouter(filiere);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            filiere.MarquerSupprime(Guid.NewGuid(), DateTime.UtcNow);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var parId = await repository.ObtenirParIdAsync(filiere.Id, etablissementId, TestContext.Current.CancellationToken);
            var liste = await repository.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);

            Assert.Null(parId);
            Assert.Empty(liste);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
