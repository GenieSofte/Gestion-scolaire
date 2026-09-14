using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Tuteurs.Queries.ObtenirTuteurs;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Api.Tests;

[Collection("Api")]
public class TuteursControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public TuteursControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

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
    public async Task Creer_puis_ObtenirListe_retourne_le_tuteur_cree()
    {
        var client = await ObtenirClientAuthentifieAsync("tuteurs1");

        var reponseCreer = await client.PostAsJsonAsync("/api/tuteurs", new CreerTuteurRequeteApi("Amadou", "Souley", "90112233", "Père", null, false));
        Assert.Equal(HttpStatusCode.Created, reponseCreer.StatusCode);

        var reponseListe = await client.GetAsync("/api/tuteurs");
        reponseListe.EnsureSuccessStatusCode();
        var tuteurs = await reponseListe.Content.ReadFromJsonAsync<List<TuteurDto>>();

        var tuteur = Assert.Single(tuteurs!);
        Assert.Equal("Amadou", tuteur.Prenom);
    }

    [Fact]
    public async Task ObtenirListe_retourne_401_sans_jeton()
    {
        var client = _fabrique.CreateClient();

        var reponse = await client.GetAsync("/api/tuteurs");

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }
}
