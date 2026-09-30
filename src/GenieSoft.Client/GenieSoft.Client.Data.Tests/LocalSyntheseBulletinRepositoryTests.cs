using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalSyntheseBulletinRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localsynthesebulletin-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_uniquement_les_syntheses_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalSyntheseBulletinRepository(contexte);
            var synthese = new SyntheseBulletin(etablissementId, Guid.NewGuid(), 13.4m, 11.2m, 3, 28);
            repository.Ajouter(synthese);
            repository.Ajouter(new SyntheseBulletin(Guid.NewGuid(), Guid.NewGuid(), 10m, 10m, 1, 20));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var syntheses = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            var trouvee = Assert.Single(syntheses);
            Assert.Equal(synthese.Id, trouvee.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task RenseignerDecision_met_a_jour_le_commentaire_et_la_decision()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalSyntheseBulletinRepository(contexte);
            var synthese = new SyntheseBulletin(Guid.NewGuid(), Guid.NewGuid(), 13.4m, 11.2m, 3, 28);
            repository.Ajouter(synthese);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            synthese.RenseignerDecision("Bon trimestre.", "Admis", DateTime.UtcNow);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var relue = (await repository.ObtenirTousAsync(synthese.EtablissementId, TestContext.Current.CancellationToken)).Single();
            Assert.Equal("Bon trimestre.", relue.CommentaireDirection);
            Assert.Equal("Admis", relue.Decision);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
