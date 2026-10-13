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
}
