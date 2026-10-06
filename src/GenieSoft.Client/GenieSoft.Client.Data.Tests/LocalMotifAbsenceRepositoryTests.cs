using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

/// <summary>Couvre l'ajout du 2026-10-05 (§58) : MotifAbsence était déjà
/// synchronisé vers la base locale, mais aucun repository ne le lisait —
/// cet écart faisait échouer tout l'écran Présences hors ligne.</summary>
public class LocalMotifAbsenceRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localmotifabsence-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_les_motifs_systeme_et_ceux_de_letablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalMotifAbsenceRepository(contexte);

            var motifSysteme = new MotifAbsence("MALADIE", "Maladie", systeme: true, etablissementId: null);
            var motifPropre = new MotifAbsence("SORTIE", "Sortie scolaire", systeme: false, etablissementId: etablissementId);
            var motifDunAutreEtablissement = new MotifAbsence("AUTRE", "Autre", systeme: false, etablissementId: Guid.NewGuid());
            repository.Ajouter(motifSysteme);
            repository.Ajouter(motifPropre);
            repository.Ajouter(motifDunAutreEtablissement);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var motifs = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            Assert.Contains(motifs, m => m.Id == motifSysteme.Id);
            Assert.Contains(motifs, m => m.Id == motifPropre.Id);
            Assert.DoesNotContain(motifs, m => m.Id == motifDunAutreEtablissement.Id);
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
            var repository = new LocalMotifAbsenceRepository(contexte);
            var motif = await repository.ObtenirParIdAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);
            Assert.Null(motif);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
