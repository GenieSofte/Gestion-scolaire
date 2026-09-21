using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalDocumentGenereRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localdocumentgenere-{Guid.NewGuid()}.db");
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
            var eleveId = Guid.NewGuid();
            var repository = new LocalDocumentGenereRepository(contexte);
            var document = new DocumentGenere(etablissementId, eleveId, "BULLETIN");
            repository.Ajouter(document);
            repository.Ajouter(new DocumentGenere(Guid.NewGuid(), Guid.NewGuid(), "ATTESTATION"));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var documents = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            var recu = Assert.Single(documents);
            Assert.Equal(document.Id, recu.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirParIdAsync_retourne_null_si_le_document_appartient_a_un_autre_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalDocumentGenereRepository(contexte);
            var document = new DocumentGenere(Guid.NewGuid(), Guid.NewGuid(), "BULLETIN");
            repository.Ajouter(document);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var recu = await repository.ObtenirParIdAsync(document.Id, Guid.NewGuid(), TestContext.Current.CancellationToken);

            Assert.Null(recu);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
