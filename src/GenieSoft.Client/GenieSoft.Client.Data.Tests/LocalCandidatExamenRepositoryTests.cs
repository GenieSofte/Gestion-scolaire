using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalCandidatExamenRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localcandidatexamen-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirParIdAsync_retrouve_le_candidat()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalCandidatExamenRepository(contexte);
            var candidat = new CandidatExamen(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

            repository.Ajouter(candidat);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var trouve = await repository.ObtenirParIdAsync(candidat.Id, etablissementId, TestContext.Current.CancellationToken);
            Assert.NotNull(trouve);
            Assert.Equal(candidat.Id, trouve!.Id);
            Assert.Equal(ResultatExamen.EnAttente, trouve.Resultat);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirParSessionAsync_filtre_par_session_et_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var sessionA = Guid.NewGuid();
            var sessionB = Guid.NewGuid();
            var repository = new LocalCandidatExamenRepository(contexte);
            repository.Ajouter(new CandidatExamen(etablissementId, sessionA, Guid.NewGuid(), Guid.NewGuid()));
            repository.Ajouter(new CandidatExamen(etablissementId, sessionA, Guid.NewGuid(), Guid.NewGuid()));
            repository.Ajouter(new CandidatExamen(etablissementId, sessionB, Guid.NewGuid(), Guid.NewGuid()));
            repository.Ajouter(new CandidatExamen(Guid.NewGuid(), sessionA, Guid.NewGuid(), Guid.NewGuid()));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var resultat = await repository.ObtenirParSessionAsync(sessionA, etablissementId, TestContext.Current.CancellationToken);
            Assert.Equal(2, resultat.Count);
            Assert.All(resultat, c => Assert.Equal(sessionA, c.SessionExamenId));
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
