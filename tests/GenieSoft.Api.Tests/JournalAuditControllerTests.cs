using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.JournalAudit.Queries.ObtenirJournalAudit;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Api.Tests;

[Collection("Api")]
public class JournalAuditControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public JournalAuditControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

    private async Task<HttpClient> ObtenirClientAuthentifieAsync(string suffixe)
    {
        var client = _fabrique.CreateClient();

        var requeteAmorcage = new HttpRequestMessage(HttpMethod.Post, "/api/amorcage/etablissement")
        {
            Content = JsonContent.Create(new AmorcerEtablissementCommand(
                "NE", $"École {suffixe}", Secteur.Prive, $"admin.{suffixe}", "MotDePasseSolide123!", "Administrateur de Test"))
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
    public async Task ObtenirListe_retourne_401_sans_jeton()
    {
        var client = _fabrique.CreateClient();

        var reponse = await client.GetAsync("/api/journal-audit");

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }

    [Fact]
    public async Task ObtenirListe_renvoie_200_avec_un_administrateur()
    {
        var client = await ObtenirClientAuthentifieAsync("audit1");

        var reponse = await client.GetAsync("/api/journal-audit");
        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);

        var entrees = await reponse.Content.ReadFromJsonAsync<List<JournalAuditEntreeDto>>();
        Assert.NotNull(entrees);
    }
}
