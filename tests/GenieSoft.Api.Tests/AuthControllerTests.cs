using System.Net;
using System.Net.Http.Json;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using Xunit;

namespace GenieSoft.Api.Tests;

[Collection("Api")]
public class AuthControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public AuthControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

    private async Task<Guid> AmorcerUnEtablissementDeTestAsync(HttpClient client, string nomUtilisateur)
    {
        var requete = new HttpRequestMessage(HttpMethod.Post, "/api/amorcage/etablissement")
        {
            Content = JsonContent.Create(new AmorcerEtablissementCommand(
                "NE", "École de test intégration", GenieSoft.Domain.Enums.Secteur.Public,
                nomUtilisateur, "MotDePasseSolide123!", "Administrateur de Test"))
        };
        requete.Headers.Add("X-Cle-Amorcage", GenieSoftApiFactory.CleAmorcageDeTest);

        var reponse = await client.SendAsync(requete);
        reponse.EnsureSuccessStatusCode();

        var resultat = await reponse.Content.ReadFromJsonAsync<AmorcerEtablissementResult>();
        return resultat!.EtablissementId;
    }

    [Fact]
    public async Task Login_retourne_200_et_un_jeton_avec_des_identifiants_corrects()
    {
        var client = _fabrique.CreateClient();
        var etablissementId = await AmorcerUnEtablissementDeTestAsync(client, "admin.test1");

        var reponse = await client.PostAsJsonAsync("/api/auth/login",
            new AuthentifierUtilisateurCommand("admin.test1", "MotDePasseSolide123!", etablissementId));

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        var resultat = await reponse.Content.ReadFromJsonAsync<AuthentifierUtilisateurResult>();
        Assert.False(string.IsNullOrWhiteSpace(resultat!.Token));
        Assert.Contains("utilisateur.consulter", resultat.Permissions);
    }

    [Fact]
    public async Task Login_retourne_401_avec_un_mauvais_mot_de_passe()
    {
        var client = _fabrique.CreateClient();
        var etablissementId = await AmorcerUnEtablissementDeTestAsync(client, "admin.test2");

        var reponse = await client.PostAsJsonAsync("/api/auth/login",
            new AuthentifierUtilisateurCommand("admin.test2", "MauvaisMotDePasse!", etablissementId));

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }

    [Fact]
    public async Task Amorcage_refuse_une_cle_damorcage_incorrecte()
    {
        var client = _fabrique.CreateClient();
        var requete = new HttpRequestMessage(HttpMethod.Post, "/api/amorcage/etablissement")
        {
            Content = JsonContent.Create(new AmorcerEtablissementCommand(
                "NE", "École Non Autorisée", GenieSoft.Domain.Enums.Secteur.Public,
                "admin.refuse", "MotDePasseSolide123!", "Nom Complet"))
        };
        requete.Headers.Add("X-Cle-Amorcage", "mauvaise-cle");

        var reponse = await client.SendAsync(requete);

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }
}
