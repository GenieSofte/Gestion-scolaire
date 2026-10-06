using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalHistoriquePresenceRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localhistoriquepresence-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirParPresenceAsync_retourne_la_ligne_la_plus_recente_dabord()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var presenceId = Guid.NewGuid();
            var repository = new LocalHistoriquePresenceRepository(contexte);

            repository.Ajouter(new HistoriquePresence(
                etablissementId, presenceId, TypeActionHistoriquePresence.Creation,
                null, StatutPresence.Absent, null, null, null, null, null, DateTime.UtcNow.AddMinutes(-5)));
            repository.Ajouter(new HistoriquePresence(
                etablissementId, presenceId, TypeActionHistoriquePresence.Modification,
                StatutPresence.Absent, StatutPresence.Retard, null, null, null, null, null, DateTime.UtcNow));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var lignes = await repository.ObtenirParPresenceAsync(presenceId, etablissementId, TestContext.Current.CancellationToken);

            Assert.Equal(2, lignes.Count);
            Assert.Equal(TypeActionHistoriquePresence.Modification, lignes[0].TypeAction);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirParPresenceAsync_retourne_vide_pour_une_autre_presence()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalHistoriquePresenceRepository(contexte);
            repository.Ajouter(new HistoriquePresence(
                etablissementId, Guid.NewGuid(), TypeActionHistoriquePresence.Creation,
                null, StatutPresence.Present, null, null, null, null, null, DateTime.UtcNow));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var lignes = await repository.ObtenirParPresenceAsync(Guid.NewGuid(), etablissementId, TestContext.Current.CancellationToken);

            Assert.Empty(lignes);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
