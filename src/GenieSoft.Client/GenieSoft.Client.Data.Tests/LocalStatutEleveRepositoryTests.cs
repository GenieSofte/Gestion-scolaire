using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalStatutEleveRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localstatuteleve-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_les_statuts_systeme_et_ceux_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalStatutEleveRepository(contexte);
            repository.Ajouter(new StatutEleve("ACTIF-TEST", "Actif", systeme: true, etablissementId: null));
            repository.Ajouter(new StatutEleve("PERSO-TEST", "Personnalisé", systeme: false, etablissementId));
            repository.Ajouter(new StatutEleve("AUTRE-TEST", "D'un autre établissement", systeme: false, Guid.NewGuid()));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var statuts = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            Assert.Equal(2, statuts.Count(s => s.Code is "ACTIF-TEST" or "PERSO-TEST"));
            Assert.DoesNotContain(statuts, s => s.Code == "AUTRE-TEST");
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    /// <summary>
    /// RAPPORT.md §39.10 : ObtenirTousAsync ne filtrait pas EstSupprime (seul
    /// repository de référence du projet dans ce cas — Matiere/NiveauClasse/...
    /// le font tous) — un doublon marqué supprimé via MarquerSupprime()
    /// continuait d'apparaître partout (menu Statut de "Nouvel élève" compris).
    /// </summary>
    [Fact]
    public async Task ObtenirTousAsync_exclut_un_statut_marque_supprime()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalStatutEleveRepository(contexte);
            var doublon = new StatutEleve("ACTIF-TEST", "Actif (doublon)", systeme: false, etablissementId);
            doublon.MarquerSupprime(supprimePar: null, DateTime.UtcNow);
            repository.Ajouter(doublon);
            repository.Ajouter(new StatutEleve("ACTIF-TEST-2", "Actif", systeme: false, etablissementId));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var statuts = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            Assert.DoesNotContain(statuts, s => s.Code == "ACTIF-TEST");
            Assert.Contains(statuts, s => s.Code == "ACTIF-TEST-2");
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
