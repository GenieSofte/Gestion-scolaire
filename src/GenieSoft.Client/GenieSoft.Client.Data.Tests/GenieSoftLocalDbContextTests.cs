using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class GenieSoftLocalDbContextTests
{
    private static async Task<(GenieSoftLocalDbContext contexte, string cheminFichier)> CreerContexteAsync()
    {
        var cheminFichier = Path.Combine(Path.GetTempPath(), $"geniesoft-test-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(cheminFichier));
        await contexte.Database.EnsureCreatedAsync();
        return (contexte, cheminFichier);
    }

    [Fact]
    public async Task Peut_inserer_et_relire_un_eleve()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var eleve = new Eleve(Guid.NewGuid(), "NE-LSA-2026-0001", "Aminata", "Souleymane", new DateTime(2012, 3, 12), Guid.NewGuid());
            contexte.Eleves.Add(eleve);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            await using var nouveauContexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(cheminFichier));
            var relu = await nouveauContexte.Eleves.FirstOrDefaultAsync(e => e.Id == eleve.Id, TestContext.Current.CancellationToken);

            Assert.NotNull(relu);
            Assert.Equal("Aminata", relu!.Prenom);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }

    [Fact]
    public async Task SaveChanges_horodate_les_champs_via_l_intercepteur_partage()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var eleve = new Eleve(Guid.NewGuid(), "NE-LSA-2026-0002", "Test", "Élève", new DateTime(2012, 1, 1), Guid.NewGuid());
            contexte.Eleves.Add(eleve);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var horodatages = eleve.ObtenirHorodatagesChamps();
            Assert.True(horodatages.ContainsKey(nameof(Eleve.Prenom)));
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }
}
