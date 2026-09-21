using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Api.Tests;

[Collection("Api")]
public class GrillesTarifairesControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public GrillesTarifairesControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

    private async Task<HttpClient> ObtenirClientAuthentifieAsync(string suffixe)
    {
        var client = _fabrique.CreateClient();

        var requeteAmorcage = new HttpRequestMessage(HttpMethod.Post, "/api/amorcage/etablissement")
        {
            Content = JsonContent.Create(new AmorcerEtablissementCommand(
                "NE", $"École {suffixe}", Secteur.Public, $"admin.{suffixe}", "MotDePasseSolide123!", "Administrateur de Test"))
        };
        requeteAmorcage.Headers.Add("X-Cle-Amorcage", GenieSoftApiFactory.CleAmorcageDeTest);
        var reponseAmorcage = await client.SendAsync(requeteAmorcage);
        reponseAmorcage.EnsureSuccessStatusCode();
        var etablissement = await reponseAmorcage.Content.ReadFromJsonAsync<AmorcerEtablissementResult>();

        var reponseLogin = await client.PostAsJsonAsync("/api/auth/login",
            new AuthentifierUtilisateurCommand($"admin.{suffixe}", "MotDePasseSolide123!", etablissement!.EtablissementId));
        reponseLogin.EnsureSuccessStatusCode();
        var resultatLogin = await reponseLogin.Content.ReadFromJsonAsync<AuthentifierUtilisateurResult>();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", resultatLogin!.Token);
        return client;
    }

    [Fact]
    public async Task Creer_puis_lister_renvoie_la_grille_avec_les_noms_resolus()
    {
        var client = await ObtenirClientAuthentifieAsync("grille1");

        var typeFrais = await client.PostAsJsonAsync("/api/types-frais", new CreerTypeFraisRequeteApi("Scolarité", "SCOL", true, true, null));
        var typeFraisId = await typeFrais.Content.ReadFromJsonAsync<Guid>();

        var periodeFrais = await client.PostAsJsonAsync("/api/periodes-frais", new CreerPeriodeFraisRequeteApi("ANNUEL", "Annuel"));
        var periodeFraisId = await periodeFrais.Content.ReadFromJsonAsync<Guid>();

        var creation = await client.PostAsJsonAsync("/api/grilles-tarifaires",
            new CreerGrilleTarifaireRequeteApi(typeFraisId, periodeFraisId, Secteur.Public, TypeEnseignement.Professionnel, 20000m));
        Assert.Equal(HttpStatusCode.Created, creation.StatusCode);

        var liste = await client.GetFromJsonAsync<List<GenieSoft.Application.GrillesTarifaires.Queries.ObtenirGrillesTarifaires.GrilleTarifaireDto>>("/api/grilles-tarifaires");
        Assert.Single(liste!);
        Assert.Equal("Scolarité", liste![0].TypeFraisNom);
        Assert.Equal("Annuel", liste[0].PeriodeFraisLibelle);
        Assert.Equal(20000m, liste[0].Montant);
    }

    [Fact]
    public async Task Creer_refuse_un_doublon_de_combinaison_avec_409()
    {
        var client = await ObtenirClientAuthentifieAsync("grille2");

        var typeFrais = await client.PostAsJsonAsync("/api/types-frais", new CreerTypeFraisRequeteApi("Inscription", "INS", true, false, null));
        var typeFraisId = await typeFrais.Content.ReadFromJsonAsync<Guid>();
        var periodeFrais = await client.PostAsJsonAsync("/api/periodes-frais", new CreerPeriodeFraisRequeteApi("ANNUEL", "Annuel"));
        var periodeFraisId = await periodeFrais.Content.ReadFromJsonAsync<Guid>();

        var premiere = await client.PostAsJsonAsync("/api/grilles-tarifaires",
            new CreerGrilleTarifaireRequeteApi(typeFraisId, periodeFraisId, Secteur.Public, TypeEnseignement.General, 15000m));
        Assert.Equal(HttpStatusCode.Created, premiere.StatusCode);

        var doublon = await client.PostAsJsonAsync("/api/grilles-tarifaires",
            new CreerGrilleTarifaireRequeteApi(typeFraisId, periodeFraisId, Secteur.Public, TypeEnseignement.General, 18000m));
        Assert.Equal(HttpStatusCode.Conflict, doublon.StatusCode);
    }

    [Fact]
    public async Task Modifier_change_le_montant()
    {
        var client = await ObtenirClientAuthentifieAsync("grille3");

        var typeFrais = await client.PostAsJsonAsync("/api/types-frais", new CreerTypeFraisRequeteApi("Scolarité", "SCOL", true, true, null));
        var typeFraisId = await typeFrais.Content.ReadFromJsonAsync<Guid>();
        var periodeFrais = await client.PostAsJsonAsync("/api/periodes-frais", new CreerPeriodeFraisRequeteApi("ANNUEL", "Annuel"));
        var periodeFraisId = await periodeFrais.Content.ReadFromJsonAsync<Guid>();
        var creation = await client.PostAsJsonAsync("/api/grilles-tarifaires",
            new CreerGrilleTarifaireRequeteApi(typeFraisId, periodeFraisId, Secteur.Public, TypeEnseignement.Professionnel, 20000m));
        var id = await creation.Content.ReadFromJsonAsync<Guid>();

        var modification = await client.PutAsJsonAsync($"/api/grilles-tarifaires/{id}", new ModifierGrilleTarifaireRequeteApi(22000m));
        Assert.Equal(HttpStatusCode.NoContent, modification.StatusCode);

        var liste = await client.GetFromJsonAsync<List<GenieSoft.Application.GrillesTarifaires.Queries.ObtenirGrillesTarifaires.GrilleTarifaireDto>>("/api/grilles-tarifaires");
        Assert.Equal(22000m, liste!.Single().Montant);
    }

    [Fact]
    public async Task Archiver_retire_la_grille_de_la_liste()
    {
        var client = await ObtenirClientAuthentifieAsync("grille4");

        var typeFrais = await client.PostAsJsonAsync("/api/types-frais", new CreerTypeFraisRequeteApi("Scolarité", "SCOL", true, true, null));
        var typeFraisId = await typeFrais.Content.ReadFromJsonAsync<Guid>();
        var periodeFrais = await client.PostAsJsonAsync("/api/periodes-frais", new CreerPeriodeFraisRequeteApi("ANNUEL", "Annuel"));
        var periodeFraisId = await periodeFrais.Content.ReadFromJsonAsync<Guid>();
        var creation = await client.PostAsJsonAsync("/api/grilles-tarifaires",
            new CreerGrilleTarifaireRequeteApi(typeFraisId, periodeFraisId, Secteur.Public, TypeEnseignement.Professionnel, 20000m));
        var id = await creation.Content.ReadFromJsonAsync<Guid>();

        var archivage = await client.DeleteAsync($"/api/grilles-tarifaires/{id}");
        Assert.Equal(HttpStatusCode.NoContent, archivage.StatusCode);

        var liste = await client.GetFromJsonAsync<List<GenieSoft.Application.GrillesTarifaires.Queries.ObtenirGrillesTarifaires.GrilleTarifaireDto>>("/api/grilles-tarifaires");
        Assert.Empty(liste!);
    }
}
