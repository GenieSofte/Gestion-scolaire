using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Application.Utilisateurs.Queries.ObtenirUtilisateurs;
using Xunit;

namespace GenieSoft.Api.Tests;

[Collection("Api")]
public class UtilisateursControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public UtilisateursControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

    private async Task<string> ObtenirJetonAdministrateurAsync(HttpClient client, string suffixe)
    {
        var requeteAmorcage = new HttpRequestMessage(HttpMethod.Post, "/api/amorcage/etablissement")
        {
            Content = JsonContent.Create(new AmorcerEtablissementCommand(
                "NE", $"École {suffixe}", GenieSoft.Domain.Enums.Secteur.Public,
                $"admin.{suffixe}", "MotDePasseSolide123!", "Administrateur de Test"))
        };
        requeteAmorcage.Headers.Add("X-Cle-Amorcage", GenieSoftApiFactory.CleAmorcageDeTest);
        var reponseAmorcage = await client.SendAsync(requeteAmorcage);
        reponseAmorcage.EnsureSuccessStatusCode();
        var etablissement = await reponseAmorcage.Content.ReadFromJsonAsync<AmorcerEtablissementResult>();

        var reponseLogin = await client.PostAsJsonAsync("/api/auth/login",
            new AuthentifierUtilisateurCommand($"admin.{suffixe}", "MotDePasseSolide123!", etablissement!.EtablissementId));
        reponseLogin.EnsureSuccessStatusCode();
        var resultatLogin = await reponseLogin.Content.ReadFromJsonAsync<AuthentifierUtilisateurResult>();

        return resultatLogin!.Token;
    }

    [Fact]
    public async Task ObtenirListe_retourne_401_sans_jeton()
    {
        var client = _fabrique.CreateClient();

        var reponse = await client.GetAsync("/api/utilisateurs");

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }

    [Fact]
    public async Task ObtenirListe_retourne_200_avec_un_jeton_administrateur_qui_possede_la_permission()
    {
        var client = _fabrique.CreateClient();
        var jeton = await ObtenirJetonAdministrateurAsync(client, "listeok");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jeton);

        var reponse = await client.GetAsync("/api/utilisateurs");

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
    }

    [Fact]
    public async Task ObtenirListe_retourne_403_avec_un_jeton_valide_mais_sans_la_permission_requise()
    {
        // Un jeton syntaxiquement valide (même émetteur/audience/clé) mais sans aucune revendication
        // "permission" ne peut pas être obtenu via /api/auth/login (le rôle ADMINISTRATEUR a toujours
        // toutes les permissions Phase 0) : on le fabrique directement pour isoler le comportement de
        // l'attribut RequierPermission de celui de la résolution des permissions par rôle (déjà couvert
        // par AuthentifierUtilisateurHandlerTests, Task 8).
        var client = _fabrique.CreateClient();
        var jetonSansPermission = FabriquerJetonSansPermission();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jetonSansPermission);

        var reponse = await client.GetAsync("/api/utilisateurs");

        Assert.Equal(HttpStatusCode.Forbidden, reponse.StatusCode);
    }

    [Fact]
    public async Task ObtenirListe_ne_retourne_que_les_utilisateurs_du_meme_etablissement()
    {
        var client = _fabrique.CreateClient();
        var jetonEtablissementA = await ObtenirJetonAdministrateurAsync(client, "isolationA");
        await ObtenirJetonAdministrateurAsync(client, "isolationB");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jetonEtablissementA);
        var reponse = await client.GetAsync("/api/utilisateurs");
        reponse.EnsureSuccessStatusCode();

        var utilisateurs = await reponse.Content.ReadFromJsonAsync<List<UtilisateurResumeDto>>();

        Assert.Single(utilisateurs!);
        Assert.Equal("admin.isolationA", utilisateurs![0].NomUtilisateur);
    }

    [Fact]
    public async Task ChangerMonMotDePasse_reussit_avec_le_bon_mot_de_passe_actuel()
    {
        var client = _fabrique.CreateClient();
        var requeteAmorcage = new HttpRequestMessage(HttpMethod.Post, "/api/amorcage/etablissement")
        {
            Content = JsonContent.Create(new AmorcerEtablissementCommand(
                "NE", "École mdpok", GenieSoft.Domain.Enums.Secteur.Public, "admin.mdpok", "MotDePasseSolide123!", "Administrateur de Test"))
        };
        requeteAmorcage.Headers.Add("X-Cle-Amorcage", GenieSoftApiFactory.CleAmorcageDeTest);
        var reponseAmorcage = await client.SendAsync(requeteAmorcage);
        reponseAmorcage.EnsureSuccessStatusCode();
        var etablissement = await reponseAmorcage.Content.ReadFromJsonAsync<AmorcerEtablissementResult>();

        var reponseLoginInitial = await client.PostAsJsonAsync("/api/auth/login",
            new AuthentifierUtilisateurCommand("admin.mdpok", "MotDePasseSolide123!", etablissement!.EtablissementId));
        reponseLoginInitial.EnsureSuccessStatusCode();
        var resultatLoginInitial = await reponseLoginInitial.Content.ReadFromJsonAsync<AuthentifierUtilisateurResult>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", resultatLoginInitial!.Token);

        var reponse = await client.PostAsJsonAsync("/api/utilisateurs/moi/mot-de-passe",
            new ChangerMonMotDePasseRequeteApi("MotDePasseSolide123!", "NouveauMotDePasseSolide456!"));
        Assert.Equal(HttpStatusCode.NoContent, reponse.StatusCode);

        // Le nouveau mot de passe permet une vraie connexion.
        var clientNouvelleConnexion = _fabrique.CreateClient();
        var reponseLogin = await clientNouvelleConnexion.PostAsJsonAsync("/api/auth/login",
            new AuthentifierUtilisateurCommand("admin.mdpok", "NouveauMotDePasseSolide456!", etablissement.EtablissementId));
        Assert.Equal(HttpStatusCode.OK, reponseLogin.StatusCode);
    }

    [Fact]
    public async Task ChangerMonMotDePasse_refuse_un_mauvais_mot_de_passe_actuel()
    {
        var client = _fabrique.CreateClient();
        var jeton = await ObtenirJetonAdministrateurAsync(client, "mdperreur");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jeton);

        var reponse = await client.PostAsJsonAsync("/api/utilisateurs/moi/mot-de-passe",
            new ChangerMonMotDePasseRequeteApi("MauvaisMotDePasse123!", "NouveauMotDePasseSolide456!"));

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }

    [Fact]
    public async Task ChangerMonMotDePasse_retourne_401_sans_jeton()
    {
        var client = _fabrique.CreateClient();

        var reponse = await client.PostAsJsonAsync("/api/utilisateurs/moi/mot-de-passe",
            new ChangerMonMotDePasseRequeteApi("Actuel123456789!", "Nouveau123456789!"));

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }

    private static string FabriquerJetonSansPermission()
    {
        var cle = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
            System.Text.Encoding.UTF8.GetBytes("cle-de-test-suffisamment-longue-pour-hmac-sha256-0123456789"));
        var identifiants = new Microsoft.IdentityModel.Tokens.SigningCredentials(cle, Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256);

        var token = new System.IdentityModel.Tokens.Jwt.JwtSecurityToken(
            issuer: "GenieSoft.Api.Tests",
            audience: "GenieSoft.Tests",
            claims: new[]
            {
                new System.Security.Claims.Claim(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString()),
                new System.Security.Claims.Claim("etablissement_id", Guid.NewGuid().ToString())
            },
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: identifiants);

        return new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().WriteToken(token);
    }
}
