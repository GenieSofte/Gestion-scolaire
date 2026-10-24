using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Application.Utilisateurs.Commands.GenererCodesSecours;
using GenieSoft.Application.Utilisateurs.Commands.RecupererCompteParCodeSecours;
using GenieSoft.Application.Utilisateurs.Queries.ObtenirEtatCodesSecours;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Api.Tests;

/// <summary>Mot de passe oublié (lot 2) de bout en bout, sur un vrai PostgreSQL : un administrateur génère ses codes, les oublie… puis
/// reprend son compte sans être connecté.</summary>
[Collection("Api")]
public class CodesSecoursTests
{
    private const string MotDePasseInitial = "MotDePasseSolide123!";
    private readonly GenieSoftApiFactory _fabrique;

    public CodesSecoursTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

    private async Task<(HttpClient client, Guid etablissementId)> AdministrateurConnecteAsync(string suffixe)
    {
        var client = _fabrique.CreateClient();
        var amorcage = new HttpRequestMessage(HttpMethod.Post, "/api/amorcage/etablissement")
        {
            Content = JsonContent.Create(new AmorcerEtablissementCommand("NE", $"École {suffixe}", GenieSoft.Domain.Enums.Secteur.Public, $"admin.{suffixe}", MotDePasseInitial, "Administrateur de Test")),
        };
        amorcage.Headers.Add("X-Cle-Amorcage", GenieSoftApiFactory.CleAmorcageDeTest);
        var etablissement = await (await client.SendAsync(amorcage)).Content.ReadFromJsonAsync<AmorcerEtablissementResult>();

        var login = await client.PostAsJsonAsync("/api/auth/login", new AuthentifierUtilisateurCommand($"admin.{suffixe}", MotDePasseInitial, etablissement!.EtablissementId));
        var jeton = (await login.Content.ReadFromJsonAsync<AuthentifierUtilisateurResult>())!.Token;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        return (client, etablissement.EtablissementId);
    }

    [Fact]
    public async Task Un_administrateur_reprend_son_compte_avec_un_code_qui_ne_sert_ensuite_plus()
    {
        var (client, etablissementId) = await AdministrateurConnecteAsync("secours");

        var generation = await client.PostAsJsonAsync("/api/utilisateurs/moi/codes-secours", new GenererCodesSecoursRequeteApi(MotDePasseInitial));
        Assert.Equal(HttpStatusCode.OK, generation.StatusCode);
        Assert.True(generation.Headers.CacheControl?.NoStore);
        var codes = (await generation.Content.ReadFromJsonAsync<GenererCodesSecoursResult>())!.Codes;
        Assert.Equal(CodesSecours.NombreParSerie, codes.Count);
        Assert.Equal(CodesSecours.NombreParSerie, (await client.GetFromJsonAsync<EtatCodesSecoursDto>("/api/utilisateurs/moi/codes-secours"))!.Restants);

        // Sans être connecté.
        var anonyme = _fabrique.CreateClient();
        var recuperation = await anonyme.PostAsJsonAsync("/api/auth/recuperation",
            new RecupererCompteParCodeSecoursCommand(etablissementId, "admin.secours", codes[0].ToLowerInvariant(), "Baobab-Fleuve-Niger-27"));
        Assert.Equal(HttpStatusCode.OK, recuperation.StatusCode);
        Assert.Equal(CodesSecours.NombreParSerie - 1, (await recuperation.Content.ReadFromJsonAsync<RecupererCompteParCodeSecoursResult>())!.CodesRestants);

        // L'ancien mot de passe ne marche plus, le nouveau oui, et l'ancienne session est coupée.
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonyme.PostAsJsonAsync("/api/auth/login", new AuthentifierUtilisateurCommand("admin.secours", MotDePasseInitial, etablissementId))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await anonyme.PostAsJsonAsync("/api/auth/login", new AuthentifierUtilisateurCommand("admin.secours", "Baobab-Fleuve-Niger-27", etablissementId))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/utilisateurs/moi/codes-secours")).StatusCode);

        // Le même code ne sert pas deux fois.
        var deuxieme = await anonyme.PostAsJsonAsync("/api/auth/recuperation",
            new RecupererCompteParCodeSecoursCommand(etablissementId, "admin.secours", codes[0], "Autre-Mot-De-Passe-Long-42"));
        Assert.Equal(HttpStatusCode.BadRequest, deuxieme.StatusCode);
    }

    [Fact]
    public async Task Identifiant_inconnu_et_code_faux_donnent_exactement_la_meme_reponse()
    {
        var (client, etablissementId) = await AdministrateurConnecteAsync("secoursfaux");
        await client.PostAsJsonAsync("/api/utilisateurs/moi/codes-secours", new GenererCodesSecoursRequeteApi(MotDePasseInitial));
        var anonyme = _fabrique.CreateClient();

        var inconnu = await anonyme.PostAsJsonAsync("/api/auth/recuperation", new RecupererCompteParCodeSecoursCommand(etablissementId, "personne", "AAAA-BBBB-CCCC", "Baobab-Fleuve-Niger-27"));
        var faux = await anonyme.PostAsJsonAsync("/api/auth/recuperation", new RecupererCompteParCodeSecoursCommand(etablissementId, "admin.secoursfaux", "AAAA-BBBB-CCCC", "Baobab-Fleuve-Niger-27"));

        Assert.Equal(HttpStatusCode.BadRequest, inconnu.StatusCode);
        Assert.Equal(inconnu.StatusCode, faux.StatusCode);
        Assert.Equal(await inconnu.Content.ReadAsStringAsync(), await faux.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Generer_des_codes_exige_le_bon_mot_de_passe()
    {
        var (client, _) = await AdministrateurConnecteAsync("secoursmdp");

        var reponse = await client.PostAsJsonAsync("/api/utilisateurs/moi/codes-secours", new GenererCodesSecoursRequeteApi("PasLeBon!"));

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
        Assert.Equal(0, (await client.GetFromJsonAsync<EtatCodesSecoursDto>("/api/utilisateurs/moi/codes-secours"))!.Restants);
    }
}
