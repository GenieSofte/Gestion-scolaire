using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalAppareilRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localappareil-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirParIdAsync_retrouve_l_appareil()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalAppareilRepository(contexte);
            var appareil = new Appareil(etablissementId, "Poste secrétariat", "Desktop");

            repository.Ajouter(appareil);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var trouve = await repository.ObtenirParIdAsync(appareil.Id, etablissementId, TestContext.Current.CancellationToken);
            Assert.NotNull(trouve);
            Assert.Equal(appareil.Id, trouve!.Id);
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
            var repository = new LocalAppareilRepository(contexte);
            repository.Ajouter(new Appareil(etablissementA, "Poste A", "Desktop"));
            repository.Ajouter(new Appareil(etablissementB, "Poste B", "Portable"));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var resultat = await repository.ObtenirTousAsync(etablissementA, TestContext.Current.CancellationToken);
            Assert.Single(resultat);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    /// <summary>Corrige Critique #2 de la 2e revue finale (2026-10-13) : un AppareilId qui
    /// change (réinstallation) doit retrouver l'état d'une empreinte déjà connue sous un AUTRE
    /// identifiant, pour qu'un Refuse déjà posé reste permanent.</summary>
    [Fact]
    public async Task ObtenirParEmpreinteAsync_trouve_un_appareil_different_partageant_lempreinte()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalAppareilRepository(contexte);
            var ancien = new Appareil(etablissementId, "Poste secrétariat", "Desktop");
            ancien.EnregistrerContact("empreinte-abc", DateTime.UtcNow);
            ancien.Refuser(DateTime.UtcNow);
            repository.Ajouter(ancien);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
            var nouveau = new Appareil(etablissementId, "Poste secrétariat (réinstallé)", "Desktop");

            var trouve = await repository.ObtenirParEmpreinteAsync(etablissementId, "empreinte-abc", nouveau.Id, TestContext.Current.CancellationToken);

            Assert.NotNull(trouve);
            Assert.Equal(ancien.Id, trouve!.Id);
            Assert.Equal(StatutLicenceAppareil.Refuse, trouve.StatutLicence);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirParEmpreinteAsync_exclut_lappareil_en_cours_de_creation()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalAppareilRepository(contexte);
            var appareil = new Appareil(etablissementId, "Poste secrétariat", "Desktop");
            appareil.EnregistrerContact("empreinte-abc", DateTime.UtcNow);
            repository.Ajouter(appareil);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var trouve = await repository.ObtenirParEmpreinteAsync(etablissementId, "empreinte-abc", appareil.Id, TestContext.Current.CancellationToken);

            Assert.Null(trouve);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
