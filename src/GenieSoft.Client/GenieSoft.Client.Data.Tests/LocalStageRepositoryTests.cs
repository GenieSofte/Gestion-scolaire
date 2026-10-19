using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalStageRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localstage-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_uniquement_les_stages_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalStageRepository(contexte);

            var eleveId = Guid.NewGuid();
            var classeId = Guid.NewGuid();
            var anneeScolaireId = Guid.NewGuid();
            var enseignantTuteurId = Guid.NewGuid();
            var dateDebut = new DateTime(2025, 9, 1, 8, 0, 0, DateTimeKind.Utc);
            var dateFin = new DateTime(2025, 9, 30, 17, 0, 0, DateTimeKind.Utc);

            var stage = new Stage(
                etablissementId, eleveId, classeId, anneeScolaireId,
                "Entreprise A", "123 Rue Test", "Développement Web",
                enseignantTuteurId, "Jean Dupont", "01234567890", "jean@test.com",
                dateDebut, dateFin, noteSur: 20);

            repository.Ajouter(stage);

            var stageAutreEtablissement = new Stage(
                Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                "Entreprise B", null, "Autre Thème",
                Guid.NewGuid(), "Marie Martin", null, null,
                dateDebut, dateFin, noteSur: 20);
            repository.Ajouter(stageAutreEtablissement);

            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var stages = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            var recu = Assert.Single(stages);
            Assert.Equal(stage.Id, recu.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    /// <summary>Point 9.1 de l'audit (2026-10-19, mécanisme transverse Archiver/Réactiver) —
    /// jusqu'ici un stage archivé disparaissait purement et simplement (comportement inverse
    /// de celui-ci), ce qui rendait toute réactivation structurellement impossible : le
    /// handler censé réactiver un stage ne pouvait plus le retrouver. Même convention que
    /// CategorieDepense/ModePaiement/Matiere (Point 10.1) : le repository ne filtre plus
    /// "!EstSupprime", chaque consommateur qui en a besoin vérifie lui-même.</summary>
    [Fact]
    public async Task Un_stage_archive_reste_retourne_par_ObtenirParIdAsync_et_ObtenirTousAsync()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalStageRepository(contexte);

            var dateDebut = new DateTime(2025, 9, 1, 8, 0, 0, DateTimeKind.Utc);
            var dateFin = new DateTime(2025, 9, 30, 17, 0, 0, DateTimeKind.Utc);

            var stage = new Stage(
                etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
                "Entreprise A", "123 Rue Test", "Développement Web",
                Guid.NewGuid(), "Jean Dupont", "01234567890", "jean@test.com",
                dateDebut, dateFin, noteSur: 20);

            repository.Ajouter(stage);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            stage.MarquerSupprime(Guid.NewGuid(), DateTime.UtcNow);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var parId = await repository.ObtenirParIdAsync(stage.Id, etablissementId, TestContext.Current.CancellationToken);
            var liste = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            Assert.NotNull(parId);
            Assert.True(parId.EstSupprime);
            Assert.Equal(stage.Id, Assert.Single(liste).Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
