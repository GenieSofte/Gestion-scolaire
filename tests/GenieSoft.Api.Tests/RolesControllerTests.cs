using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Roles.Queries.ObtenirRoles;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using Xunit;

namespace GenieSoft.Api.Tests;

[Collection("Api")]
public class RolesControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public RolesControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

    [Fact]
    public async Task ObtenirListe_retourne_les_5_roles_systeme()
    {
        var client = _fabrique.CreateClient();

        var requeteAmorcage = new HttpRequestMessage(HttpMethod.Post, "/api/amorcage/etablissement")
        {
            Content = JsonContent.Create(new AmorcerEtablissementCommand(
                "NE", "École Roles", GenieSoft.Domain.Enums.Secteur.Public,
                "admin.roles", "MotDePasseSolide123!", "Administrateur de Test"))
        };
        requeteAmorcage.Headers.Add("X-Cle-Amorcage", GenieSoftApiFactory.CleAmorcageDeTest);
        var reponseAmorcage = await client.SendAsync(requeteAmorcage);
        reponseAmorcage.EnsureSuccessStatusCode();
        var etablissement = await reponseAmorcage.Content.ReadFromJsonAsync<AmorcerEtablissementResult>();

        var reponseLogin = await client.PostAsJsonAsync("/api/auth/login",
            new AuthentifierUtilisateurCommand("admin.roles", "MotDePasseSolide123!", etablissement!.EtablissementId));
        reponseLogin.EnsureSuccessStatusCode();
        var resultatLogin = await reponseLogin.Content.ReadFromJsonAsync<AuthentifierUtilisateurResult>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", resultatLogin!.Token);

        var roles = await (await client.GetAsync("/api/roles")).Content.ReadFromJsonAsync<List<RoleDto>>();

        Assert.Equal(5, roles!.Count);
        Assert.Contains(roles, r => r.Code == "ADMINISTRATEUR");
        Assert.Contains(roles, r => r.Code == "ENSEIGNANT");
        Assert.Contains(roles, r => r.Code == "SECRETARIAT");
        Assert.Contains(roles, r => r.Code == "COMPTABLE");
        Assert.Contains(roles, r => r.Code == "VIE_SCOLAIRE");
    }
}
