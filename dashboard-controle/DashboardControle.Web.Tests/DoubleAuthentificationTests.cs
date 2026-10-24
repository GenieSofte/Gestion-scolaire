using System.Net;
using System.Text.RegularExpressions;
using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace DashboardControle.Web.Tests;

/// <summary>Horloge du serveur fixée par le test : le test calcule le même code que l'application du téléphone.</summary>
public sealed class HorlogeReglable : TimeProvider
{
    public DateTimeOffset Maintenant { get; set; } = new(2026, 10, 24, 8, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Maintenant;
}

public sealed class DashboardDoubleAuthentificationFactory : WebApplicationFactory<Program>
{
    public const string Secret = "JBSWY3DPEHPK3PXPJBSWY3DPEHPK3PXP";

    public HorlogeReglable Horloge { get; } = new();

    /// <summary>Vide : la double authentification n'est pas encore configurée (première mise en service).</summary>
    public string SecretConfigure { get; init; } = Secret;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("CompteAdmin:NomUtilisateur", DashboardFactory.NomUtilisateur);
        builder.UseSetting("CompteAdmin:MotDePasseHache", new PasswordHasher<object>().HashPassword(null!, DashboardFactory.MotDePasseClair));
        builder.UseSetting("CompteAdmin:SecretDoubleAuthentification", SecretConfigure);
        builder.UseSetting("LimitationDebit:Connexion:PermitLimit", "1000");
        builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(Horloge));
    }
}

public sealed class DashboardSansDoubleAuthentificationFactory : WebApplicationFactory<Program>
{
    public HorlogeReglable Horloge { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("CompteAdmin:NomUtilisateur", DashboardFactory.NomUtilisateur);
        builder.UseSetting("CompteAdmin:MotDePasseHache", new PasswordHasher<object>().HashPassword(null!, DashboardFactory.MotDePasseClair));
        builder.UseSetting("CompteAdmin:SecretDoubleAuthentification", string.Empty);
        builder.UseSetting("LimitationDebit:Connexion:PermitLimit", "1000");
        builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(Horloge));
    }
}

internal static class AidesFormulaires
{
    public static string Jeton(string html)
    {
        const string marqueur = "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"";
        var debut = html.IndexOf(marqueur, StringComparison.Ordinal) + marqueur.Length;
        return html[debut..html.IndexOf('"', debut)];
    }

    public static string Champ(string html, string nom) =>
        Regex.Match(html, $"name=\"{nom}\" value=\"([^\"]*)\"").Groups[1].Value is { Length: > 0 } v
            ? WebUtility.HtmlDecode(v)
            : WebUtility.HtmlDecode(Regex.Match(html, $"value=\"([^\"]*)\"[^>]*name=\"{nom}\"").Groups[1].Value);

    public static async Task<HttpResponseMessage> PosterAsync(HttpClient client, string page, Dictionary<string, string> champs, string? htmlSource = null)
    {
        htmlSource ??= await (await client.GetAsync(page)).Content.ReadAsStringAsync();
        champs["__RequestVerificationToken"] = Jeton(htmlSource);
        return await client.PostAsync(page, new FormUrlEncodedContent(champs));
    }

    public static Task<HttpResponseMessage> SaisirMotDePasseAsync(HttpClient client, string motDePasse = DashboardFactory.MotDePasseClair) =>
        PosterAsync(client, "/Connexion", new() { ["NomUtilisateur"] = DashboardFactory.NomUtilisateur, ["MotDePasse"] = motDePasse });
}

/// <summary>Connexion en deux étapes du dashboard GénieSoft : mot de passe, puis code de l'application d'authentification (lot 3).</summary>
public class DoubleAuthentificationTests : IClassFixture<DashboardDoubleAuthentificationFactory>
{
    private readonly DashboardDoubleAuthentificationFactory _fabrique;

    public DoubleAuthentificationTests(DashboardDoubleAuthentificationFactory fabrique) => _fabrique = fabrique;

    private HttpClient Client() => _fabrique.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });

    private static int _minutes;

    /// <summary>Avance l'horloge de 5 minutes à chaque appel et rend le code du moment. Un code accepté rend refusés tous ceux d'avant ou de la
    /// même période (anti-réutilisation) : l'horloge ne doit donc jamais reculer d'un test à l'autre, quel que soit l'ordre d'exécution.</summary>
    private string CodeSuivant()
    {
        _fabrique.Horloge.Maintenant = new DateTimeOffset(2026, 10, 24, 8, 0, 0, TimeSpan.Zero).AddMinutes(Interlocked.Add(ref _minutes, 5));
        return CodeTotp.Calculer(DashboardDoubleAuthentificationFactory.Secret, _fabrique.Horloge.Maintenant);
    }

    private static Task<HttpResponseMessage> SaisirCodeAsync(HttpClient client, string code) =>
        AidesFormulaires.PosterAsync(client, "/Verification", new() { ["Code"] = code });

    [Fact]
    public async Task Le_mot_de_passe_seul_n_ouvre_pas_le_dashboard()
    {
        var client = Client();

        var reponse = await AidesFormulaires.SaisirMotDePasseAsync(client);

        Assert.Equal(HttpStatusCode.Redirect, reponse.StatusCode);
        Assert.Equal("/Verification", reponse.Headers.Location!.OriginalString);
        var index = await client.GetAsync("/Index");
        Assert.Equal(HttpStatusCode.Redirect, index.StatusCode);
        Assert.Contains("/Connexion", index.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Le_bon_code_ouvre_le_dashboard()
    {
        var client = Client();
        var code = CodeSuivant();
        await AidesFormulaires.SaisirMotDePasseAsync(client);

        var reponse = await SaisirCodeAsync(client, code[..3] + " " + code[3..]);

        Assert.Equal(HttpStatusCode.Redirect, reponse.StatusCode);
        Assert.Equal("/", reponse.Headers.Location!.OriginalString);
        // Session ouverte : la page protégée n'est plus renvoyée vers la connexion (son contenu lit une base absente en test).
        Assert.NotEqual(HttpStatusCode.Redirect, (await client.GetAsync("/Index")).StatusCode);
        var cookie = reponse.Headers.GetValues("Set-Cookie").First(c => c.StartsWith("GenieSchool.Controle=", StringComparison.Ordinal));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Un_mauvais_code_est_refuse_avec_les_essais_restants()
    {
        var client = Client();
        CodeSuivant();
        await AidesFormulaires.SaisirMotDePasseAsync(client);

        var reponse = await SaisirCodeAsync(client, "000000");

        var page = WebUtility.HtmlDecode(await reponse.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        Assert.Contains("Code incorrect", page);
        Assert.Contains("4 essai(s) restant(s)", page);
    }

    /// <summary>Un code vu par-dessus l'épaule ne permet pas une seconde connexion, même dans ses 30 secondes de validité.</summary>
    [Fact]
    public async Task Un_code_ne_sert_qu_une_fois()
    {
        var code = CodeSuivant();
        var premier = Client();
        await AidesFormulaires.SaisirMotDePasseAsync(premier);
        Assert.Equal(HttpStatusCode.Redirect, (await SaisirCodeAsync(premier, code)).StatusCode);

        var second = Client();
        await AidesFormulaires.SaisirMotDePasseAsync(second);
        var reponse = await SaisirCodeAsync(second, code);

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        Assert.Contains("déjà servi", WebUtility.HtmlDecode(await reponse.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task Cinq_mauvais_codes_renvoient_au_mot_de_passe()
    {
        var client = Client();
        CodeSuivant();
        await AidesFormulaires.SaisirMotDePasseAsync(client);

        HttpResponseMessage reponse = null!;
        for (var i = 0; i < DoubleAuthentification.EssaisMax; i++) reponse = await SaisirCodeAsync(client, "000000");

        Assert.Equal(HttpStatusCode.Redirect, reponse.StatusCode);
        Assert.Equal("/Connexion", reponse.Headers.Location!.OriginalString);
        // L'étape intermédiaire est fermée : la vérification renvoie maintenant au mot de passe.
        var verification = await client.GetAsync("/Verification");
        Assert.Equal("/Connexion", verification.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task La_verification_sans_mot_de_passe_prealable_renvoie_a_la_connexion()
    {
        var reponse = await Client().GetAsync("/Verification");

        Assert.Equal(HttpStatusCode.Redirect, reponse.StatusCode);
        Assert.Equal("/Connexion", reponse.Headers.Location!.OriginalString);
    }

    /// <summary>Une fois la 2FA configurée, un mot de passe dérobé ne permet jamais d'enrôler un autre téléphone.</summary>
    [Fact]
    public async Task L_activation_est_impossible_une_fois_configuree()
    {
        var client = Client();
        await AidesFormulaires.SaisirMotDePasseAsync(client);

        var reponse = await client.GetAsync("/ActiverDoubleAuthentification");

        Assert.Equal(HttpStatusCode.Redirect, reponse.StatusCode);
        Assert.Equal("/Verification", reponse.Headers.Location!.OriginalString);
    }
}

/// <summary>Première mise en service : pas encore de secret configuré.</summary>
public class ActivationDoubleAuthentificationTests : IClassFixture<DashboardSansDoubleAuthentificationFactory>
{
    private readonly DashboardSansDoubleAuthentificationFactory _fabrique;

    public ActivationDoubleAuthentificationTests(DashboardSansDoubleAuthentificationFactory fabrique) => _fabrique = fabrique;

    [Fact]
    public async Task Sans_secret_le_mot_de_passe_mene_a_l_activation_qui_donne_la_variable_apres_un_premier_code_et_le_dashboard_reste_ferme()
    {
        var client = _fabrique.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });

        var connexion = await AidesFormulaires.SaisirMotDePasseAsync(client);
        Assert.Equal("/ActiverDoubleAuthentification", connexion.Headers.Location!.OriginalString);

        var page = await (await client.GetAsync("/ActiverDoubleAuthentification")).Content.ReadAsStringAsync();
        Assert.Contains("data:image/png;base64,", page);
        var cle = Regex.Match(page, "<code class=\"cle-manuelle\">([A-Z2-7 ]+)</code>").Groups[1].Value.Replace(" ", string.Empty);
        Assert.Equal(32, cle.Length);
        var secretProtege = AidesFormulaires.Champ(page, "SecretProtege");

        // Un mauvais code : la page reste, avec le même code QR.
        var refus = await AidesFormulaires.PosterAsync(client, "/ActiverDoubleAuthentification",
            new() { ["SecretProtege"] = secretProtege, ["Code"] = "000000" }, page);
        var pageRefus = await refus.Content.ReadAsStringAsync();
        Assert.Contains("Code incorrect", pageRefus);
        Assert.Contains(CodeTotp.FormaterPourSaisie(cle), pageRefus);

        var reussite = await AidesFormulaires.PosterAsync(client, "/ActiverDoubleAuthentification",
            new() { ["SecretProtege"] = secretProtege, ["Code"] = CodeTotp.Calculer(cle, _fabrique.Horloge.Maintenant) }, pageRefus);
        var pageReussite = await reussite.Content.ReadAsStringAsync();
        Assert.Contains("CompteAdmin__SecretDoubleAuthentification", pageReussite);
        Assert.Contains(cle, pageReussite);

        // Toujours fermé tant que la variable n'est pas posée.
        var index = await client.GetAsync("/Index");
        Assert.Contains("/Connexion", index.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Un_secret_propose_falsifie_est_refuse()
    {
        var client = _fabrique.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        await AidesFormulaires.SaisirMotDePasseAsync(client);
        var page = await (await client.GetAsync("/ActiverDoubleAuthentification")).Content.ReadAsStringAsync();

        var reponse = await AidesFormulaires.PosterAsync(client, "/ActiverDoubleAuthentification",
            new() { ["SecretProtege"] = "JBSWY3DPEHPK3PXP", ["Code"] = CodeTotp.Calculer("JBSWY3DPEHPK3PXP", _fabrique.Horloge.Maintenant) }, page);

        Assert.Equal(HttpStatusCode.Redirect, reponse.StatusCode);
        Assert.Equal("/Connexion", reponse.Headers.Location!.OriginalString);
    }
}
