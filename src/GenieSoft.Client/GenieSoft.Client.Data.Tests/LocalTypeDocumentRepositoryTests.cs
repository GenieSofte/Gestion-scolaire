using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalTypeDocumentRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localtypedocument-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_les_types_systeme_et_ceux_de_l_etablissement_seulement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalTypeDocumentRepository(contexte);

            var systeme = new TypeDocument("Carte scolaire", obligatoire: true, systeme: true, etablissementId: null);
            var proprePourEtablissement = new TypeDocument("Diplôme interne", obligatoire: false, systeme: false, etablissementId: etablissementId);
            var autreEtablissement = new TypeDocument("Contrat local", obligatoire: false, systeme: false, etablissementId: Guid.NewGuid());

            repository.Ajouter(systeme);
            repository.Ajouter(proprePourEtablissement);
            repository.Ajouter(autreEtablissement);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var types = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            Assert.Equal(2, types.Count); // aucune pièce d'office : l'ancien certificat de nationalité est archivé par migration
            Assert.DoesNotContain(types, t => t.Id == TypeDocument.IdCertificatNationalite);
            Assert.Contains(types, t => t.Id == systeme.Id);
            Assert.Contains(types, t => t.Id == proprePourEtablissement.Id);
            Assert.DoesNotContain(types, t => t.Id == autreEtablissement.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
