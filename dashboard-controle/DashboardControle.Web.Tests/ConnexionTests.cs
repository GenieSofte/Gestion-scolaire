using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace DashboardControle.Web.Tests;

public sealed class DashboardFactory : WebApplicationFactory<Program>
{
    public const string NomUtilisateur = "operateur";
    public const string MotDePasseClair = "MotDePasseSolideOperateur123!";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var hacheur = new PasswordHasher<object>();
        builder.UseSetting("CompteAdmin:NomUtilisateur", NomUtilisateur);
        builder.UseSetting("CompteAdmin:MotDePasseHache", hacheur.HashPassword(null!, MotDePasseClair));
    }
}

public class ConnexionTests : IClassFixture<DashboardFactory>
{
    private readonly DashboardFactory _fabrique;

    public ConnexionTests(DashboardFactory fabrique) => _fabrique = fabrique;

    private static string ExtraireJetonAntiCsrf(string html)
    {
        const string marqueur = "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"";
        var debut = html.IndexOf(marqueur, StringComparison.Ordinal) + marqueur.Length;
        var fin = html.IndexOf('"', debut);
        return html[debut..fin];
    }

    [Fact]
    public async Task Acceder_a_une_page_protegee_sans_session_redirige_vers_connexion()
    {
        var client = _fabrique.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var reponse = await client.GetAsync("/Index");
        Assert.Equal(HttpStatusCode.Redirect, reponse.StatusCode);
        Assert.Contains("/Connexion", reponse.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Connexion_avec_de_mauvais_identifiants_est_rejetee()
    {
        var client = _fabrique.CreateClient();
        var pageConnexion = await client.GetAsync("/Connexion");
        var jeton = ExtraireJetonAntiCsrf(await pageConnexion.Content.ReadAsStringAsync());

        var formulaire = new Dictionary<string, string>
        {
            ["NomUtilisateur"] = DashboardFactory.NomUtilisateur,
            ["MotDePasse"] = "mauvais-mot-de-passe",
            ["__RequestVerificationToken"] = jeton,
        };
        var reponse = await client.PostAsync("/Connexion", new FormUrlEncodedContent(formulaire));
        reponse.EnsureSuccessStatusCode();
        var contenu = await reponse.Content.ReadAsStringAsync();
        Assert.Contains("Identifiants invalides", contenu);
    }

    [Fact]
    public async Task Connexion_avec_de_bons_identifiants_cree_une_session_et_redirige()
    {
        var client = _fabrique.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var pageConnexion = await client.GetAsync("/Connexion");
        var jeton = ExtraireJetonAntiCsrf(await pageConnexion.Content.ReadAsStringAsync());

        var formulaire = new Dictionary<string, string>
        {
            ["NomUtilisateur"] = DashboardFactory.NomUtilisateur,
            ["MotDePasse"] = DashboardFactory.MotDePasseClair,
            ["__RequestVerificationToken"] = jeton,
        };
        var reponse = await client.PostAsync("/Connexion", new FormUrlEncodedContent(formulaire));

        Assert.Equal(HttpStatusCode.Redirect, reponse.StatusCode);
    }
}
