using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalMatiereRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localmatiere-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirToutesAsync_retourne_la_matiere_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalMatiereRepository(contexte);
            var matiere = new Matiere(etablissementId, "Mathématiques", "MATH");

            repository.Ajouter(matiere);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var matieres = await repository.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Single(matieres);
            Assert.Equal("Mathématiques", matieres[0].Nom);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirToutesAsync_ne_retourne_pas_les_matieres_d_un_autre_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalMatiereRepository(contexte);
            repository.Ajouter(new Matiere(Guid.NewGuid(), "Physique", "PHYS"));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var matieres = await repository.ObtenirToutesAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);
            Assert.Empty(matieres);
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
            var repository = new LocalMatiereRepository(contexte);
            var matiere = await repository.ObtenirParIdAsync(Guid.NewGuid(), Guid.NewGuid(), TestContext.Current.CancellationToken);
            Assert.Null(matiere);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
