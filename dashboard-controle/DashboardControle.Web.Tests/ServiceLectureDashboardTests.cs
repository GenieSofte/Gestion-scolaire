using DashboardControle.Web.Services;
using GenieSoft.Infrastructure.Persistence.Configurations;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace DashboardControle.Web.Tests;

[Collection("BaseAvecSchemaGenieSoft")]
public class ServiceLectureDashboardTests
{
    private readonly BaseAvecSchemaGenieSoftFixture _fixture;

    public ServiceLectureDashboardTests(BaseAvecSchemaGenieSoftFixture fixture) => _fixture = fixture;

    private ServiceLectureDashboard CreerService()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnexionLectureBaseDeDonnees"] = _fixture.ChaineConnexionDashboardLecture,
            })
            .Build();
        return new ServiceLectureDashboard(configuration);
    }

    [Fact]
    public async Task ObtenirEtablissementsAsync_renvoie_le_nombre_deleves_actifs_et_total()
    {
        Guid etablissementId;
        await using (var contexte = _fixture.CreerContexteSuperutilisateur())
        {
            var etablissement = new GenieSoft.Domain.Entities.Etablissement(
                PaysConfiguration.IdNiger, "École service lecture", GenieSoft.Domain.Enums.Secteur.Public);
            contexte.Etablissements.Add(etablissement);
            var statutActif = new GenieSoft.Domain.Entities.StatutEleve("ACTIF-SVC", "Actif", systeme: false, etablissement.Id, compteCommeActif: true);
            contexte.StatutsEleves.Add(statutActif);
            var eleve = new GenieSoft.Domain.Entities.Eleve(etablissement.Id, "NE-SVC-001", "Test", "Service", new DateTime(2012, 1, 1), statutActif.Id);
            contexte.Eleves.Add(eleve);
            await contexte.SaveChangesAsync();
            etablissementId = etablissement.Id;
        }

        var service = CreerService();
        var resultats = await service.ObtenirEtablissementsAsync(CancellationToken.None);

        var resultat = Assert.Single(resultats, e => e.EtablissementId == etablissementId);
        Assert.Equal("École service lecture", resultat.Nom);
        Assert.Equal(1, resultat.NombreActifs);
        Assert.Equal(1, resultat.NombreTotal);
    }

    /// <summary>Le code que la fiche de l'école affiche pour rattacher ses postes (2026-10-28), lu avec le seul rôle en lecture du tableau de bord.</summary>
    [Fact]
    public async Task ObtenirEtablissementAsync_rend_le_code_de_rattachement_des_postes()
    {
        GenieSoft.Domain.Entities.CodeRattachementEtablissement code;
        await using (var contexte = _fixture.CreerContexteSuperutilisateur())
        {
            var etablissement = new GenieSoft.Domain.Entities.Etablissement(
                PaysConfiguration.IdNiger, "École code de rattachement", GenieSoft.Domain.Enums.Secteur.Public);
            contexte.Etablissements.Add(etablissement);
            code = new GenieSoft.Domain.Entities.CodeRattachementEtablissement(etablissement.Id, DateTime.UtcNow);
            contexte.CodesRattachement.Add(code);
            await contexte.SaveChangesAsync();
        }

        var resultat = await CreerService().ObtenirEtablissementAsync(code.EtablissementId, CancellationToken.None);

        Assert.Equal(code.Code, resultat!.CodeRattachement);
    }

    [Fact]
    public async Task ObtenirEtablissementsAsync_exclut_un_etablissement_soft_supprime()
    {
        Guid etablissementId;
        await using (var contexte = _fixture.CreerContexteSuperutilisateur())
        {
            var etablissement = new GenieSoft.Domain.Entities.Etablissement(
                PaysConfiguration.IdNiger, "École supprimée service lecture", GenieSoft.Domain.Enums.Secteur.Public);
            contexte.Etablissements.Add(etablissement);
            await contexte.SaveChangesAsync();
            etablissementId = etablissement.Id;

            etablissement.MarquerSupprime(supprimePar: null, maintenant: DateTime.UtcNow);
            await contexte.SaveChangesAsync();
        }

        var service = CreerService();
        var resultats = await service.ObtenirEtablissementsAsync(CancellationToken.None);

        Assert.DoesNotContain(resultats, e => e.EtablissementId == etablissementId);
    }

    [Fact]
    public async Task ObtenirAppareilsAsync_renvoie_les_appareils_dun_etablissement()
    {
        Guid etablissementId;
        await using (var contexte = _fixture.CreerContexteSuperutilisateur())
        {
            var etablissement = new GenieSoft.Domain.Entities.Etablissement(
                PaysConfiguration.IdNiger, "École appareils", GenieSoft.Domain.Enums.Secteur.Public);
            contexte.Etablissements.Add(etablissement);
            var appareil = new GenieSoft.Domain.Entities.Appareil(etablissement.Id, "Poste principal", "Desktop");
            contexte.Appareils.Add(appareil);
            await contexte.SaveChangesAsync();
            etablissementId = etablissement.Id;
        }

        var service = CreerService();
        var resultats = await service.ObtenirAppareilsAsync(etablissementId, CancellationToken.None);

        var resultat = Assert.Single(resultats);
        Assert.Equal("Poste principal", resultat.NomAppareil);
        Assert.Null(resultat.DerniereSync);
        Assert.Equal("EnAttente", resultat.StatutLicence);
        Assert.NotNull(resultat.DateDebutAttente);
    }

    private static async Task<Guid> AjouterCompteAsync(GenieSoft.Infrastructure.Persistence.GenieSoftDbContext contexte, Guid etablissementId,
        string nomUtilisateur, Guid roleId)
    {
        var utilisateur = new GenieSoft.Domain.Entities.Utilisateur(etablissementId, nomUtilisateur, "hash-jamais-lu", $"Compte {nomUtilisateur}");
        contexte.Utilisateurs.Add(utilisateur);
        contexte.Set<GenieSoft.Domain.Entities.UtilisateurRole>().Add(
            new GenieSoft.Domain.Entities.UtilisateurRole(etablissementId, utilisateur.Id, roleId, true, null));
        await contexte.SaveChangesAsync();
        return utilisateur.Id;
    }

    [Fact]
    public async Task ObtenirAdministrateursAsync_ne_renvoie_que_les_administrateurs_de_l_etablissement()
    {
        Guid etablissementId, administrateurId, enseignantId, administrateurAilleursId;
        await using (var contexte = _fixture.CreerContexteSuperutilisateur())
        {
            var etablissement = new GenieSoft.Domain.Entities.Etablissement(PaysConfiguration.IdNiger, "École administrateurs", GenieSoft.Domain.Enums.Secteur.Public);
            var autre = new GenieSoft.Domain.Entities.Etablissement(PaysConfiguration.IdNiger, "Autre école administrateurs", GenieSoft.Domain.Enums.Secteur.Prive);
            contexte.Etablissements.AddRange(etablissement, autre);
            await contexte.SaveChangesAsync();
            etablissementId = etablissement.Id;
            administrateurId = await AjouterCompteAsync(contexte, etablissement.Id, "dir.lecture", GenieSoft.Persistence.Commun.Configurations.RoleConfiguration.IdRoleAdministrateur);
            enseignantId = await AjouterCompteAsync(contexte, etablissement.Id, "ens.lecture", GenieSoft.Persistence.Commun.Configurations.RoleConfiguration.IdRoleEnseignant);
            administrateurAilleursId = await AjouterCompteAsync(contexte, autre.Id, "dir.ailleurs", GenieSoft.Persistence.Commun.Configurations.RoleConfiguration.IdRoleAdministrateur);
        }

        var service = CreerService();
        var administrateurs = await service.ObtenirAdministrateursAsync(etablissementId, CancellationToken.None);

        var administrateur = Assert.Single(administrateurs);
        Assert.Equal(administrateurId, administrateur.UtilisateurId);
        Assert.Equal("dir.lecture", administrateur.NomUtilisateur);
        Assert.True(administrateur.Actif);
        Assert.Null(await service.ObtenirAdministrateurAsync(etablissementId, enseignantId, CancellationToken.None));
        Assert.Null(await service.ObtenirAdministrateurAsync(etablissementId, administrateurAilleursId, CancellationToken.None));
        Assert.NotNull(await service.ObtenirAdministrateurAsync(etablissementId, administrateurId, CancellationToken.None));
    }

    [Fact]
    public async Task Le_role_du_dashboard_ne_lit_toujours_pas_la_table_utilisateur()
    {
        await using var connexion = new Npgsql.NpgsqlConnection(_fixture.ChaineConnexionDashboardLecture);
        await connexion.OpenAsync();
        await using var commande = new Npgsql.NpgsqlCommand("SELECT mot_de_passe_hash FROM utilisateur LIMIT 1", connexion);

        var erreur = await Assert.ThrowsAsync<Npgsql.PostgresException>(() => commande.ExecuteScalarAsync());

        Assert.Equal("42501", erreur.SqlState); // permission refusée
    }

    [Fact]
    public async Task ObtenirPaysAsync_lit_le_referentiel_avec_le_role_restreint()
    {
        await using (var contexte = _fixture.CreerContexteSuperutilisateur())
        {
            contexte.Etablissements.Add(new GenieSoft.Domain.Entities.Etablissement(
                PaysConfiguration.IdNiger, "École pays lecture", GenieSoft.Domain.Enums.Secteur.Public));
            await contexte.SaveChangesAsync();
        }

        var service = CreerService();
        var pays = await service.ObtenirPaysAsync(CancellationToken.None);
        var niger = await service.ObtenirPaysParCodeAsync(" ne ", CancellationToken.None);

        var resultat = Assert.Single(pays, p => p.Code == "NE");
        Assert.Equal("République du Niger", resultat.IntituleEtat);
        Assert.Equal(["#E05206", "#FFFFFF", "#0DB02B"], resultat.Couleurs);
        Assert.Contains("Tillabéri", resultat.Regions);
        Assert.True(resultat.NombreEtablissements >= 1);
        Assert.NotNull(niger);
        Assert.Equal("Niger", niger.Nom);
        Assert.Null(await service.ObtenirPaysParCodeAsync("ZZ", CancellationToken.None));
    }
}
