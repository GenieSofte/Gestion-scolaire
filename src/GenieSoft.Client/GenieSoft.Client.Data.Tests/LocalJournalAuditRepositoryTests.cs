using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalJournalAuditRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localjournalaudit-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task ObtenirTousAsync_retourne_les_entrees_de_l_etablissement_les_plus_recentes_en_premier()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var utilisateurId = Guid.NewGuid();
            var repository = new LocalJournalAuditRepository(contexte);

            var ancienne = new JournalAudit(etablissementId, utilisateurId, "Connexion", DateTime.UtcNow.AddHours(-2), module: "Auth");
            var recente = new JournalAudit(etablissementId, utilisateurId, "Paiement enregistré", DateTime.UtcNow, module: "Finances");
            var autreEtablissement = new JournalAudit(Guid.NewGuid(), utilisateurId, "Connexion", DateTime.UtcNow);

            repository.Ajouter(ancienne);
            repository.Ajouter(recente);
            repository.Ajouter(autreEtablissement);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var entrees = await repository.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);

            Assert.Equal(2, entrees.Count);
            Assert.Equal(recente.Id, entrees[0].Id);
            Assert.Equal(ancienne.Id, entrees[1].Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
