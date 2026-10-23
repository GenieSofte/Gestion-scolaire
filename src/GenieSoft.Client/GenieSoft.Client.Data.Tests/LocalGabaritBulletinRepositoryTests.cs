using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

/// <summary>Miroir de EfGabaritBulletinRepositoryTests (Infrastructure) — Point 2 de l'audit,
/// lot 1 : rendu de bulletin piloté par gabarit.</summary>
public class LocalGabaritBulletinRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localgabaritbulletin-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_les_gabarits_systeme_et_ceux_de_letablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalGabaritBulletinRepository(contexte);
            var gabaritPersonnalise = new GabaritBulletin("Gabarit personnalisé", null, null, null, false, systeme: false, etablissementId, false);
            repository.Ajouter(gabaritPersonnalise);
            repository.Ajouter(new GabaritBulletin("Gabarit d'une autre école", null, null, null, false, systeme: false, Guid.NewGuid(), false));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var resultat = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            Assert.Contains(resultat, g => g.Id == gabaritPersonnalise.Id);
            // Les 3 gabarits système seedés (migration InitialCreate + AjoutGabaritBulletinIdEtGabaritsSystemeBulletin)
            // sont visibles par TOUT établissement (EtablissementId == null).
            Assert.Contains(resultat, g => g.Nom == "Gabarit standard" && g.Systeme);
            // Le lot 2 du §114 les renomme d'après les deux modèles prêts à l'emploi et leur donne une définition typée.
            Assert.Contains(resultat, g => g.Nom == ModelesBulletinPrets.NomCollegeLycee && g.Systeme && g.DefinitionTypee is not null);
            Assert.Contains(resultat, g => g.Nom == ModelesBulletinPrets.NomFormationProfessionnelle && g.Systeme && g.DefinitionTypee is not null);
            Assert.DoesNotContain(resultat, g => g.Nom == "Gabarit d'une autre école");
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirParIdAsync_retourne_le_gabarit_correspondant()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var repository = new LocalGabaritBulletinRepository(contexte);
            var gabarit = new GabaritBulletin("Gabarit de test", null, null, null, false, systeme: false, Guid.NewGuid(), false);
            repository.Ajouter(gabarit);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var trouve = await repository.ObtenirParIdAsync(gabarit.Id, TestContext.Current.CancellationToken);

            Assert.NotNull(trouve);
            Assert.Equal("Gabarit de test", trouve.Nom);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
