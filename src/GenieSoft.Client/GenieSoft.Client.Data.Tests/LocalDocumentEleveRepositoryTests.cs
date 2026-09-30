using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalDocumentEleveRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localdocumenteleve-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_uniquement_les_documents_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalDocumentEleveRepository(contexte);
            var document = new DocumentEleve(etablissementId, Guid.NewGuid(), Guid.NewGuid(), fourni: true);
            repository.Ajouter(document);
            repository.Ajouter(new DocumentEleve(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var documents = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            var trouve = Assert.Single(documents);
            Assert.Equal(document.Id, trouve.Id);
            Assert.True(trouve.Fourni);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
