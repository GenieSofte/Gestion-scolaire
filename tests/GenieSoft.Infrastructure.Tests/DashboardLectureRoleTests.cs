using GenieSoft.Infrastructure.Persistence.Configurations;
using Npgsql;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSqlAvecMigrations")]
public class DashboardLectureRoleTests
{
    private readonly DashboardLectureFixture _fixture;

    public DashboardLectureRoleTests(DashboardLectureFixture fixture) => _fixture = fixture;

    /// <summary>Un élève actif et un élève explicitement rendu inactif via ChangerStatut —
    /// le constructeur d'Eleve pose TOUJOURS Actif=true au départ (vérifié dans
    /// src/GenieSoft.Domain/Entities/Eleve.cs), donc l'élève "inactif" doit passer par
    /// ChangerStatut(..., compteCommeActif: false, ...) après construction.</summary>
    private static async Task<Guid> SemerUnEtablissementAvecUnEleveActifEtUnInactifAsync(DashboardLectureFixture fixture)
    {
        await using var contexte = fixture.CreerContexteSuperutilisateur();
        var etablissement = new GenieSoft.Domain.Entities.Etablissement(
            PaysConfiguration.IdNiger, "École dashboard test", GenieSoft.Domain.Enums.Secteur.Public);
        contexte.Etablissements.Add(etablissement);

        var statutActif = new GenieSoft.Domain.Entities.StatutEleve("ACTIF-DASH", "Actif", systeme: false, etablissement.Id, compteCommeActif: true);
        var statutArchive = new GenieSoft.Domain.Entities.StatutEleve("ARCHIVE-DASH", "Archivé", systeme: false, etablissement.Id, compteCommeActif: false);
        contexte.StatutsEleves.Add(statutActif);
        contexte.StatutsEleves.Add(statutArchive);

        var eleveActif = new GenieSoft.Domain.Entities.Eleve(etablissement.Id, "NE-DASH-001", "Actif", "Test", new DateTime(2012, 1, 1), statutActif.Id);
        var eleveInactif = new GenieSoft.Domain.Entities.Eleve(etablissement.Id, "NE-DASH-002", "Archive", "Test", new DateTime(2012, 1, 1), statutArchive.Id);
        eleveInactif.ChangerStatut(statutArchive.Id, compteCommeActif: false, DateTime.UtcNow);
        contexte.Eleves.Add(eleveActif);
        contexte.Eleves.Add(eleveInactif);

        await contexte.SaveChangesAsync();
        return etablissement.Id;
    }

    [Fact]
    public async Task La_vue_dashboard_nombre_eleves_compte_separement_les_actifs_et_le_total()
    {
        var etablissementId = await SemerUnEtablissementAvecUnEleveActifEtUnInactifAsync(_fixture);

        await using var connexion = new NpgsqlConnection(_fixture.ChaineConnexionDashboardLecture);
        await connexion.OpenAsync();
        await using var commande = new NpgsqlCommand(
            "SELECT nombre_actifs, nombre_total FROM dashboard_nombre_eleves WHERE etablissement_id = @id", connexion);
        commande.Parameters.AddWithValue("id", etablissementId);
        await using var lecteur = await commande.ExecuteReaderAsync();

        Assert.True(await lecteur.ReadAsync());
        Assert.Equal(1L, lecteur.GetInt64(0));
        Assert.Equal(2L, lecteur.GetInt64(1));
    }

    [Fact]
    public async Task Le_role_dashboard_lecture_ne_peut_pas_lire_la_table_eleve_directement()
    {
        await using var connexion = new NpgsqlConnection(_fixture.ChaineConnexionDashboardLecture);
        await connexion.OpenAsync();
        await using var commande = new NpgsqlCommand("SELECT * FROM eleve LIMIT 1", connexion);

        var exception = await Assert.ThrowsAsync<PostgresException>(() => commande.ExecuteReaderAsync());
        Assert.Equal("42501", exception.SqlState); // insufficient_privilege
    }

    [Fact]
    public async Task Le_role_dashboard_lecture_ne_peut_pas_ecrire_sur_etablissement()
    {
        var etablissementId = await SemerUnEtablissementAvecUnEleveActifEtUnInactifAsync(_fixture);

        await using var connexion = new NpgsqlConnection(_fixture.ChaineConnexionDashboardLecture);
        await connexion.OpenAsync();
        await using var commande = new NpgsqlCommand(
            "UPDATE etablissement SET nom = 'Pirate' WHERE etablissement_id = @id", connexion);
        commande.Parameters.AddWithValue("id", etablissementId);

        var exception = await Assert.ThrowsAsync<PostgresException>(() => commande.ExecuteNonQueryAsync());
        Assert.Equal("42501", exception.SqlState);
    }
}
