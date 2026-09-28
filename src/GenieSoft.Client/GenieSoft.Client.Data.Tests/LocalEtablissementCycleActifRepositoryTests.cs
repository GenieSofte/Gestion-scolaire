using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalEtablissementCycleActifRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localetablissementcycleactif-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirParCycleAsync_retrouve_le_cycle_actif()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalEtablissementCycleActifRepository(contexte);
            var cycleActif = new EtablissementCycleActif(etablissementId, Cycle.College);

            repository.Ajouter(cycleActif);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var trouve = await repository.ObtenirParCycleAsync(etablissementId, Cycle.College, TestContext.Current.CancellationToken);
            Assert.NotNull(trouve);
            Assert.Equal(cycleActif.Id, trouve!.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirTousAsync_filtre_par_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementA = Guid.NewGuid();
            var etablissementB = Guid.NewGuid();
            var repository = new LocalEtablissementCycleActifRepository(contexte);
            repository.Ajouter(new EtablissementCycleActif(etablissementA, Cycle.Primaire));
            repository.Ajouter(new EtablissementCycleActif(etablissementA, Cycle.Lycee));
            repository.Ajouter(new EtablissementCycleActif(etablissementB, Cycle.College));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var resultat = await repository.ObtenirTousAsync(etablissementA, TestContext.Current.CancellationToken);
            Assert.Equal(2, resultat.Count);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
