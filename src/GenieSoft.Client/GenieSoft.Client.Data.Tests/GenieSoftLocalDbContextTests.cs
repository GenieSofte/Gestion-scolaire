using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Persistence.Commun.Configurations;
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
    public async Task Base_neuve_expose_parametre_local_et_les_colonnes_de_quarantaine()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var cx = contexte.Database.GetDbConnection();
            await cx.OpenAsync(TestContext.Current.CancellationToken);
            using var cmd = cx.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM pragma_table_info('changement_sortant') WHERE name IN ('NbTentatives','DerniereErreur','EnQuarantaine','DateQuarantaine')";
            Assert.Equal(4L, Convert.ToInt64(await cmd.ExecuteScalarAsync(TestContext.Current.CancellationToken)));
            cmd.CommandText = "SELECT COUNT(*) FROM pragma_table_info('parametre_local')";
            Assert.Equal(2L, Convert.ToInt64(await cmd.ExecuteScalarAsync(TestContext.Current.CancellationToken)));
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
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

    [Fact]
    public async Task Le_contexte_local_persiste_un_utilisateur_avec_son_role()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var role = new Role("TEST", "Rôle de test", systeme: false, Guid.NewGuid());
            var utilisateur = new Utilisateur(Guid.NewGuid(), "test.local", "hash", "Nom Complet");
            contexte.Roles.Add(role);
            contexte.Utilisateurs.Add(utilisateur);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            // Le rôle ADMINISTRATEUR et les ~117 permissions/liaisons sont
            // déjà seedés via HasData (mêmes configurations que le serveur) :
            // on filtre sur nos propres données plutôt que d'asserter un
            // compte brut de table.
            Assert.Equal(1, await contexte.Roles.CountAsync(r => r.Code == "TEST", TestContext.Current.CancellationToken));
            Assert.Equal(1, await contexte.Utilisateurs.CountAsync(u => u.NomUtilisateur == "test.local", TestContext.Current.CancellationToken));
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }

    [Fact]
    public async Task Le_contexte_local_persiste_un_statut_eleve_personnalise_et_systeme()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var statutSysteme = new StatutEleve("ACTIF-TEST", "Actif", systeme: true, etablissementId: null);
            var statutPersonnalise = new StatutEleve("REDOUBLANT-TEST", "Redoublant (test)", systeme: false, etablissementId);
            contexte.StatutsEleves.Add(statutSysteme);
            contexte.StatutsEleves.Add(statutPersonnalise);

            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(2, await contexte.StatutsEleves.CountAsync(
                s => s.Code == "ACTIF-TEST" || s.Code == "REDOUBLANT-TEST", TestContext.Current.CancellationToken));
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }

    [Fact]
    public async Task Le_contexte_local_persiste_un_motif_absence_personnalise_et_systeme()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var motifSysteme = new MotifAbsence("MALADIE-TEST", "Maladie", systeme: true, etablissementId: null);
            var motifPersonnalise = new MotifAbsence("SORTIE-SCOLAIRE-TEST", "Sortie scolaire (test)", systeme: false, etablissementId);
            contexte.MotifsAbsence.Add(motifSysteme);
            contexte.MotifsAbsence.Add(motifPersonnalise);

            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(2, await contexte.MotifsAbsence.CountAsync(
                m => m.Code == "MALADIE-TEST" || m.Code == "SORTIE-SCOLAIRE-TEST", TestContext.Current.CancellationToken));
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }

    [Fact]
    public async Task Le_contexte_local_persiste_un_bareme_notation_personnalise_et_systeme()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var baremeSysteme = new BaremeNotation(noteMaximale: 20m, systeme: true, etablissementId: null, regleArrondi: "SYSTEME-TEST");
            var baremePersonnalise = new BaremeNotation(noteMaximale: 10m, systeme: false, etablissementId, regleArrondi: "PERSO-TEST");
            contexte.BaremesNotation.Add(baremeSysteme);
            contexte.BaremesNotation.Add(baremePersonnalise);

            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(2, await contexte.BaremesNotation.CountAsync(
                b => b.RegleArrondi == "SYSTEME-TEST" || b.RegleArrondi == "PERSO-TEST", TestContext.Current.CancellationToken));
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }

    [Fact]
    public async Task Le_contexte_local_persiste_un_type_frais_personnalise_et_systeme()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var typeSysteme = new TypeFrais("Frais système (test)", "SYSTEME-TEST", obligatoire: true, recurrent: false, montantDefaut: null, systeme: true, etablissementId: null);
            var typePersonnalise = new TypeFrais("Frais personnalisé (test)", "PERSO-TEST", obligatoire: false, recurrent: true, montantDefaut: 5000m, systeme: false, etablissementId);
            contexte.TypesFrais.Add(typeSysteme);
            contexte.TypesFrais.Add(typePersonnalise);

            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(2, await contexte.TypesFrais.CountAsync(
                t => t.Code == "SYSTEME-TEST" || t.Code == "PERSO-TEST", TestContext.Current.CancellationToken));

            // decimal(12,2) est un type Postgres partagé tel quel avec SQLite
            // (affinité NUMERIC) : on vérifie explicitement que le montant
            // survit au round-trip, pas seulement le nombre de lignes —
            // premier lot où de l'argent transite par ce cache local.
            var relu = await contexte.TypesFrais.SingleAsync(
                t => t.Code == "PERSO-TEST", TestContext.Current.CancellationToken);
            Assert.Equal(5000m, relu.MontantDefaut);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }

    [Fact]
    public async Task Le_contexte_local_seme_le_gabarit_bulletin_systeme_via_HasData()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var gabaritSysteme = await contexte.GabaritsBulletin.SingleOrDefaultAsync(
                g => g.Id == GabaritBulletinConfiguration.IdGabaritSystemeParDefaut, TestContext.Current.CancellationToken);

            Assert.NotNull(gabaritSysteme);
            Assert.True(gabaritSysteme!.Systeme);
            Assert.Equal("Gabarit standard", gabaritSysteme.Nom);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }

    [Fact]
    public async Task Le_contexte_local_persiste_un_gabarit_bulletin_personnalise()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var gabaritPersonnalise = new GabaritBulletin(
                "Gabarit personnalisé (test)", null, null, null,
                parDefaut: false, systeme: false, etablissementId, validationAvantPublication: false);
            contexte.GabaritsBulletin.Add(gabaritPersonnalise);

            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(1, await contexte.GabaritsBulletin.CountAsync(
                g => g.Nom == "Gabarit personnalisé (test)", TestContext.Current.CancellationToken));
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }

    [Fact]
    public async Task Le_contexte_local_persiste_un_appareil()
    {
        var (contexte, cheminFichier) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var appareil = new Appareil(etablissementId, "Tablette de test", "Android");
            contexte.Appareils.Add(appareil);

            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(1, await contexte.Appareils.CountAsync(
                a => a.NomAppareil == "Tablette de test", TestContext.Current.CancellationToken));
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(cheminFichier);
        }
    }
}
