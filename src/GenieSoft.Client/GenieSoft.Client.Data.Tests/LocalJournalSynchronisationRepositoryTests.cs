using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalJournalSynchronisationRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localjournalsync-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_uniquement_les_journaux_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var appareilId = Guid.NewGuid();
            var repository = new LocalJournalSynchronisationRepository(contexte);

            var journal = new JournalSynchronisation(etablissementId, appareilId, DateTime.UtcNow.AddMinutes(-5));
            var autreEtablissement = new JournalSynchronisation(Guid.NewGuid(), appareilId, DateTime.UtcNow);

            repository.Ajouter(journal);
            repository.Ajouter(autreEtablissement);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var journaux = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            var trouve = Assert.Single(journaux);
            Assert.Equal(journal.Id, trouve.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
