using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class OutboxSaveChangesInterceptorTests
{
    private static async Task<(GenieSoftLocalDbContext contexte, string cheminFichier)> CreerContexteAsync()
    {
        var cheminFichier = Path.Combine(Path.GetTempPath(), $"geniesoft-outbox-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(cheminFichier));
        await contexte.Database.EnsureCreatedAsync();
        return (contexte, cheminFichier);
    }

    [Fact]
    public async Task Ajouter_un_eleve_produit_une_ligne_d_outbox_de_creation()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var eleve = new Eleve(Guid.NewGuid(), "NE-LSA-2026-0003", "Test", "Outbox", new DateTime(2012, 1, 1), Guid.NewGuid());
            contexte.Eleves.Add(eleve);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var enAttente = await contexte.ChangementsSortants.Where(c => !c.EstEnvoye).ToListAsync(TestContext.Current.CancellationToken);

            Assert.Single(enAttente);
            Assert.Equal("eleve", enAttente[0].NomTable);
            Assert.Equal("Creation", enAttente[0].TypeOperation);
            Assert.Equal(eleve.Id, enAttente[0].EnregistrementId);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }

    [Fact]
    public async Task SaveChanges_n_enfile_pas_une_entite_ajoutee_pendant_une_application_distante()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            contexte.ApplicationDistanteEnCours = true;
            var eleve = new Eleve(Guid.NewGuid(), "NE-LSA-2026-0004", "Test", "PullDistant", new DateTime(2012, 1, 1), Guid.NewGuid());
            contexte.Eleves.Add(eleve);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var enAttente = await contexte.ChangementsSortants.Where(c => !c.EstEnvoye).ToListAsync(TestContext.Current.CancellationToken);

            Assert.Empty(enAttente);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }
}
