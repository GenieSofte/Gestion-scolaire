using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalPresenceRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localpresence-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirTousAsync_retourne_la_presence_de_l_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalPresenceRepository(contexte);
            var presence = new Presence(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow.Date, StatutPresence.Present);

            repository.Ajouter(presence);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var presences = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
            Assert.Single(presences);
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
            var repository = new LocalPresenceRepository(contexte);
            var presence = await repository.ObtenirParIdAsync(Guid.NewGuid(), Guid.NewGuid(), TestContext.Current.CancellationToken);
            Assert.Null(presence);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirTousAsync_et_ObtenirParIdAsync_excluent_les_presences_supprimees()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalPresenceRepository(contexte);
            var presence = new Presence(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow.Date, StatutPresence.Absent);
            presence.MarquerSupprime(null, DateTime.UtcNow);
            repository.Ajouter(presence);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            Assert.Null(await repository.ObtenirParIdAsync(presence.Id, etablissementId, TestContext.Current.CancellationToken));
            Assert.Empty(await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken));
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
