using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Roles.Queries.ObtenirRoles;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Application.Utilisateurs.Commands.CreerUtilisateur;
using GenieSoft.Application.Utilisateurs.Commands.ReinitialiserMotDePasse;
using GenieSoft.Application.Utilisateurs.Queries.ObtenirUtilisateurs;
using GenieSoft.Persistence.Commun.Configurations;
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
        // Identité et tampon de sécurité d'un VRAI compte (sinon le jeton est refusé dès l'authentification, 401), permissions retirées.
        var jetonReel = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(await ObtenirJetonAdministrateurAsync(client, "sanspermission"));
        var jetonSansPermission = FabriquerJetonSansPermission(jetonReel);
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
        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);

        // L'ancien jeton est révoqué ; le jeton renvoyé prolonge la session qui a fait le changement.
        var ancienneSession = await client.GetAsync("/api/utilisateurs");
        Assert.Equal(HttpStatusCode.Unauthorized, ancienneSession.StatusCode);
        var nouveauJeton = (await reponse.Content.ReadFromJsonAsync<GenieSoft.Application.Utilisateurs.Commands.ChangerMonMotDePasse.ChangerMonMotDePasseResult>())!.Token;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", nouveauJeton);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/utilisateurs")).StatusCode);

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

        // 400 et non 401 : la session reste valable, c'est le mot de passe redemandé qui est faux (un 401 se lisait « session expirée » sur le poste).
        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/utilisateurs")).StatusCode);
    }

    [Fact]
    public async Task ReinitialiserMotDePasse_refuse_sans_le_bon_mot_de_passe_de_l_administrateur_et_ne_change_rien()
    {
        var client = _fabrique.CreateClient();
        var jetonAdmin = await ObtenirJetonAdministrateurAsync(client, "reinitrefus");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jetonAdmin);
        var reponseCreation = await client.PostAsJsonAsync("/api/utilisateurs", new CreerUtilisateurRequeteApi("s.reinitrefus", "Secrétaire Refus", RoleConfiguration.IdRoleAdministrateur));
        var utilisateurCree = await reponseCreation.Content.ReadFromJsonAsync<CreerUtilisateurResult>();

        var reponse = await client.PostAsJsonAsync($"/api/utilisateurs/{utilisateurCree!.Id}/reinitialiser-mot-de-passe", new ReinitialiserMotDePasseRequeteApi("PasLeBonMotDePasse!"));

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
        // Le mot de passe temporaire d'origine fonctionne toujours : rien n'a été réinitialisé.
        var login = await _fabrique.CreateClient().PostAsJsonAsync("/api/auth/login",
            new AuthentifierUtilisateurCommand("s.reinitrefus", utilisateurCree.MotDePasseTemporaire, ObtenirEtablissementIdDepuisJeton(jetonAdmin)));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task ChangerMonMotDePasse_retourne_401_sans_jeton()
    {
        var client = _fabrique.CreateClient();

        var reponse = await client.PostAsJsonAsync("/api/utilisateurs/moi/mot-de-passe",
            new ChangerMonMotDePasseRequeteApi("Actuel123456789!", "Nouveau123456789!"));

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }

    [Fact]
    public async Task Creer_genere_un_mot_de_passe_qui_permet_la_connexion_et_exige_un_changement()
    {
        var client = _fabrique.CreateClient();
        var jetonAdmin = await ObtenirJetonAdministrateurAsync(client, "creeok");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jetonAdmin);

        var reponse = await client.PostAsJsonAsync("/api/utilisateurs", new CreerUtilisateurRequeteApi("s.secretaire", "Secrétaire Test", RoleConfiguration.IdRoleAdministrateur));
        Assert.Equal(HttpStatusCode.Created, reponse.StatusCode);
        var resultat = await reponse.Content.ReadFromJsonAsync<CreerUtilisateurResult>();
        Assert.NotEqual(Guid.Empty, resultat!.Id);
        Assert.True(resultat.MotDePasseTemporaire.Length >= 12);

        var etablissement = ObtenirEtablissementIdDepuisJeton(jetonAdmin);
        var clientConnexion = _fabrique.CreateClient();
        var reponseLogin = await clientConnexion.PostAsJsonAsync("/api/auth/login",
            new AuthentifierUtilisateurCommand("s.secretaire", resultat.MotDePasseTemporaire, etablissement));
        reponseLogin.EnsureSuccessStatusCode();
        var resultatLogin = await reponseLogin.Content.ReadFromJsonAsync<AuthentifierUtilisateurResult>();
        Assert.True(resultatLogin!.DoitChangerMotDePasse);
    }

    [Fact]
    public async Task ReinitialiserMotDePasse_genere_un_nouveau_mot_de_passe_qui_permet_la_connexion()
    {
        var client = _fabrique.CreateClient();
        var jetonAdmin = await ObtenirJetonAdministrateurAsync(client, "reinitok");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jetonAdmin);

        var reponseCreation = await client.PostAsJsonAsync("/api/utilisateurs", new CreerUtilisateurRequeteApi("s.reinit", "Secrétaire Réinit", RoleConfiguration.IdRoleAdministrateur));
        var utilisateurCree = await reponseCreation.Content.ReadFromJsonAsync<CreerUtilisateurResult>();

        var reponse = await client.PostAsJsonAsync($"/api/utilisateurs/{utilisateurCree!.Id}/reinitialiser-mot-de-passe", new ReinitialiserMotDePasseRequeteApi("MotDePasseSolide123!"));
        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        var resultat = await reponse.Content.ReadFromJsonAsync<ReinitialiserMotDePasseResult>();
        Assert.NotEqual(utilisateurCree.MotDePasseTemporaire, resultat!.MotDePasseTemporaire);

        var etablissement = ObtenirEtablissementIdDepuisJeton(jetonAdmin);
        var clientConnexion = _fabrique.CreateClient();
        var reponseLogin = await clientConnexion.PostAsJsonAsync("/api/auth/login",
            new AuthentifierUtilisateurCommand("s.reinit", resultat.MotDePasseTemporaire, etablissement));
        Assert.Equal(HttpStatusCode.OK, reponseLogin.StatusCode);
    }

    /// <summary>Un jeton volé ne survit pas à la réinitialisation du mot de passe de sa victime par un administrateur.</summary>
    [Fact]
    public async Task ReinitialiserMotDePasse_revoque_les_jetons_deja_emis_pour_ce_compte()
    {
        var client = _fabrique.CreateClient();
        var jetonAdmin = await ObtenirJetonAdministrateurAsync(client, "revocation");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jetonAdmin);
        var reponseCreation = await client.PostAsJsonAsync("/api/utilisateurs", new CreerUtilisateurRequeteApi("s.revoque", "Secrétaire Révoquée", RoleConfiguration.IdRoleAdministrateur));
        var utilisateurCree = await reponseCreation.Content.ReadFromJsonAsync<CreerUtilisateurResult>();

        var clientCible = _fabrique.CreateClient();
        var login = await clientCible.PostAsJsonAsync("/api/auth/login",
            new AuthentifierUtilisateurCommand("s.revoque", utilisateurCree!.MotDePasseTemporaire, ObtenirEtablissementIdDepuisJeton(jetonAdmin)));
        var jetonCible = (await login.Content.ReadFromJsonAsync<AuthentifierUtilisateurResult>())!.Token;
        clientCible.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jetonCible);
        Assert.Equal(HttpStatusCode.OK, (await clientCible.GetAsync("/api/utilisateurs")).StatusCode);

        var reinitialisation = await client.PostAsJsonAsync($"/api/utilisateurs/{utilisateurCree.Id}/reinitialiser-mot-de-passe", new ReinitialiserMotDePasseRequeteApi("MotDePasseSolide123!"));
        reinitialisation.EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Unauthorized, (await clientCible.GetAsync("/api/utilisateurs")).StatusCode);
    }

    /// <summary>AUDIT Z7 : la suspension d'une école coupe aussitôt les jetons déjà émis, pas seulement les prochaines connexions.</summary>
    [Fact]
    public async Task La_suspension_de_l_ecole_revoque_les_jetons_deja_emis()
    {
        var client = _fabrique.CreateClient();
        var jeton = await ObtenirJetonAdministrateurAsync(client, "suspension");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/utilisateurs")).StatusCode);

        var etablissementId = ObtenirEtablissementIdDepuisJeton(jeton);
        using (var portee = _fabrique.Services.CreateScope())
        {
            var contexte = portee.ServiceProvider.GetRequiredService<GenieSoft.Infrastructure.Persistence.GenieSoftDbContext>();
            var etablissement = await contexte.Etablissements.SingleAsync(e => e.Id == etablissementId);
            etablissement.Suspendre("Test AUDIT Z7", DateTime.UtcNow);
            await contexte.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/utilisateurs")).StatusCode);
    }

    [Fact]
    public async Task ChangerStatut_desactive_puis_reactive_un_utilisateur()
    {
        var client = _fabrique.CreateClient();
        var jetonAdmin = await ObtenirJetonAdministrateurAsync(client, "statutok");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jetonAdmin);

        var reponseCreation = await client.PostAsJsonAsync("/api/utilisateurs", new CreerUtilisateurRequeteApi("s.statut", "Secrétaire Statut", RoleConfiguration.IdRoleAdministrateur));
        var utilisateurCree = await reponseCreation.Content.ReadFromJsonAsync<CreerUtilisateurResult>();

        var reponseDesactiver = await client.PutAsJsonAsync($"/api/utilisateurs/{utilisateurCree!.Id}/statut", new ChangerStatutActifUtilisateurRequeteApi(false));
        Assert.Equal(HttpStatusCode.NoContent, reponseDesactiver.StatusCode);

        var liste = await (await client.GetAsync("/api/utilisateurs")).Content.ReadFromJsonAsync<List<UtilisateurResumeDto>>();
        Assert.False(liste!.Single(u => u.Id == utilisateurCree.Id).Actif);

        var reponseReactiver = await client.PutAsJsonAsync($"/api/utilisateurs/{utilisateurCree.Id}/statut", new ChangerStatutActifUtilisateurRequeteApi(true));
        Assert.Equal(HttpStatusCode.NoContent, reponseReactiver.StatusCode);

        liste = await (await client.GetAsync("/api/utilisateurs")).Content.ReadFromJsonAsync<List<UtilisateurResumeDto>>();
        Assert.True(liste!.Single(u => u.Id == utilisateurCree.Id).Actif);
    }

    /// <summary>Audit RBAC (2026-10-07) : un utilisateur créé avec un rôle en a un autre après
    /// AssignerRole — jamais un cumul des deux (voir AssignerRoleUtilisateurHandler).</summary>
    [Fact]
    public async Task AssignerRole_remplace_le_role_principal()
    {
        var client = _fabrique.CreateClient();
        var jetonAdmin = await ObtenirJetonAdministrateurAsync(client, "role");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jetonAdmin);

        var roles = await (await client.GetAsync("/api/roles")).Content.ReadFromJsonAsync<List<RoleDto>>();
        var roleSecretariat = roles!.Single(r => r.Code == "SECRETARIAT");
        var roleComptable = roles!.Single(r => r.Code == "COMPTABLE");

        var reponseCreation = await client.PostAsJsonAsync("/api/utilisateurs", new CreerUtilisateurRequeteApi("e.secretaire", "Elhadji Secrétaire", roleSecretariat.Id));
        var utilisateurCree = await reponseCreation.Content.ReadFromJsonAsync<CreerUtilisateurResult>();

        var liste = await (await client.GetAsync("/api/utilisateurs")).Content.ReadFromJsonAsync<List<UtilisateurResumeDto>>();
        Assert.Equal(roleSecretariat.Id, liste!.Single(u => u.Id == utilisateurCree!.Id).RoleId);

        var reponseAssignation = await client.PutAsJsonAsync($"/api/utilisateurs/{utilisateurCree!.Id}/role", new AssignerRoleUtilisateurRequeteApi(roleComptable.Id));
        Assert.Equal(HttpStatusCode.NoContent, reponseAssignation.StatusCode);

        liste = await (await client.GetAsync("/api/utilisateurs")).Content.ReadFromJsonAsync<List<UtilisateurResumeDto>>();
        Assert.Equal(roleComptable.Id, liste!.Single(u => u.Id == utilisateurCree.Id).RoleId);
    }

    private static Guid ObtenirEtablissementIdDepuisJeton(string jetonAdmin)
    {
        var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
        var jeton = handler.ReadJwtToken(jetonAdmin);
        return Guid.Parse(jeton.Claims.Single(c => c.Type == "etablissement_id").Value);
    }

    private static string FabriquerJetonSansPermission(System.IdentityModel.Tokens.Jwt.JwtSecurityToken jetonReel)
    {
        var cle = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
            System.Text.Encoding.UTF8.GetBytes("cle-de-test-suffisamment-longue-pour-hmac-sha256-0123456789"));
        var identifiants = new Microsoft.IdentityModel.Tokens.SigningCredentials(cle, Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256);

        var token = new System.IdentityModel.Tokens.Jwt.JwtSecurityToken(
            issuer: "GenieSoft.Api.Tests",
            audience: "GenieSoft.Tests",
            claims: new[]
            {
                new System.Security.Claims.Claim(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub, jetonReel.Subject),
                new System.Security.Claims.Claim("etablissement_id", jetonReel.Claims.First(c => c.Type == "etablissement_id").Value),
                new System.Security.Claims.Claim("tampon_securite", jetonReel.Claims.First(c => c.Type == "tampon_securite").Value)
            },
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: identifiants);

        return new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().WriteToken(token);
    }
}
