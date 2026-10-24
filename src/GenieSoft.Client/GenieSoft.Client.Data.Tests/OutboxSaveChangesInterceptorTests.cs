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

    /// <summary>Reproduit le motif de quarantaine signalé le 2026-10-24 (Point 4 de
    /// l'audit) : ServiceAuthLocale.SeConnecterAsync met à jour Utilisateur.DerniereConnexion
    /// à CHAQUE connexion hors-ligne via un SaveChanges normal — sans ce correctif, cette
    /// modification finissait dans l'Outbox, puis était rejetée par PousserChangementsHandler
    /// ("la gestion des utilisateurs... est gérée exclusivement par le serveur"), et mise en
    /// quarantaine après 3 tentatives. Table "utilisateur"/"utilisateurrole"/"appareil" : le
    /// serveur les refuse PAR CONCEPTION (voir PousserChangementsHandler), donc aucune écriture
    /// locale sur ces 3 tables ne doit jamais atteindre l'Outbox, quel que soit l'appelant.</summary>
    [Fact]
    public async Task Modifier_un_utilisateur_localement_ne_produit_aucune_ligne_d_outbox()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var utilisateur = new Utilisateur(Guid.NewGuid(), "test.outbox", "hash", "Test Outbox");
            contexte.Utilisateurs.Add(utilisateur);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            utilisateur.EnregistrerConnexionReussie(DateTime.UtcNow);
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
