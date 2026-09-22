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
public class EtablissementTypesEnseignementControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public EtablissementTypesEnseignementControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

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
    public async Task Activer_puis_lister_renvoie_le_type_enseignement_active()
    {
        var client = await ObtenirClientAuthentifieAsync("typesens1");

        var creation = await client.PostAsJsonAsync("/api/etablissement-types-enseignement", new ActiverTypeEnseignementRequeteApi(TypeEnseignement.Professionnel));
        Assert.Equal(HttpStatusCode.Created, creation.StatusCode);

        var liste = await client.GetFromJsonAsync<List<object>>("/api/etablissement-types-enseignement");
        Assert.Single(liste!);
    }

    [Fact]
    public async Task Activer_refuse_un_doublon_avec_409()
    {
        var client = await ObtenirClientAuthentifieAsync("typesens2");

        var premiere = await client.PostAsJsonAsync("/api/etablissement-types-enseignement", new ActiverTypeEnseignementRequeteApi(TypeEnseignement.General));
        Assert.Equal(HttpStatusCode.Created, premiere.StatusCode);

        var doublon = await client.PostAsJsonAsync("/api/etablissement-types-enseignement", new ActiverTypeEnseignementRequeteApi(TypeEnseignement.General));
        Assert.Equal(HttpStatusCode.Conflict, doublon.StatusCode);
    }
}
