using System.Net;
using System.Text;
using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DashboardControle.Web.Tests;

/// <summary>Faux serveur de l'Api : rend la réponse choisie par le test et garde les requêtes reçues (corps lu à l'arrivée).</summary>
public sealed class FausseApiRecuperation : HttpMessageHandler
{
    public Func<HttpResponseMessage> Reponse { get; set; } = () => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
    public List<(HttpRequestMessage Requete, string Corps)> Requetes { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requetes.Add((request, request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken)));
        return Reponse();
    }

    public static HttpResponseMessage MotDePasse(string motDePasse) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(
            $$"""{"motDePasseTemporaire":"{{motDePasse}}","expireLe":"2026-10-26T09:00:00Z","nomUtilisateur":"d.issa","nomComplet":"Directeur Issa"}""",
            Encoding.UTF8, "application/json"),
    };
}

public sealed class FausseLectureAdministrateurs : ILectureAdministrateurs
{
    public static readonly Guid EtablissementId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid AdministrateurId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly AdministrateurLecture Administrateur = new(AdministrateurId, "d.issa", "Directeur Issa", true, null, null);

    public Task<IReadOnlyList<AdministrateurLecture>> ObtenirAdministrateursAsync(Guid etablissementId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<AdministrateurLecture>>(etablissementId == EtablissementId ? [Administrateur] : []);

    public Task<AdministrateurLecture?> ObtenirAdministrateurAsync(Guid etablissementId, Guid utilisateurId, CancellationToken ct) =>
        Task.FromResult(etablissementId == EtablissementId && utilisateurId == AdministrateurId ? Administrateur : null);

    public Task<EtablissementLecture?> ObtenirEtablissementAsync(Guid etablissementId, CancellationToken ct) =>
        Task.FromResult(etablissementId == EtablissementId
            ? new EtablissementLecture(EtablissementId, "Lycée Issa Korombé", true, 0, 0, false, null, null)
            : null);
}

public sealed class DashboardRecuperationFactory : WebApplicationFactory<Program>
{
    public const string CleApi = "cle-dashboard-de-test";

    public HorlogeReglable Horloge { get; } = new();
    public FausseApiRecuperation Api { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("CompteAdmin:NomUtilisateur", DashboardFactory.NomUtilisateur);
        builder.UseSetting("CompteAdmin:MotDePasseHache", new PasswordHasher<object>().HashPassword(null!, DashboardFactory.MotDePasseClair));
        builder.UseSetting("CompteAdmin:SecretDoubleAuthentification", DashboardDoubleAuthentificationFactory.Secret);
        builder.UseSetting("LimitationDebit:Connexion:PermitLimit", "1000");
        builder.UseSetting("ApiDashboardEtablissements:UrlBase", "https://api.exemple.test/");
        builder.UseSetting("ApiDashboardEtablissements:CleSecrete", CleApi);
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Horloge);
            services.AddScoped<ILectureAdministrateurs, FausseLectureAdministrateurs>();
            services.AddHttpClient<ServiceRelaisRecuperationAdministrateur>().ConfigurePrimaryHttpMessageHandler(() => Api);
        });
    }
}

/// <summary>Récupération assistée d'un administrateur depuis le dashboard GénieSoft (mot de passe oublié, lot 4).</summary>
public class RecuperationAdministrateurTests : IClassFixture<DashboardRecuperationFactory>
{
    private static readonly string Page =
        $"/RecuperationAdministrateur/{FausseLectureAdministrateurs.EtablissementId}/{FausseLectureAdministrateurs.AdministrateurId}";

    private const string MotifValable = "Appel du directeur, rappel au numéro officiel de l'école.";

    private readonly DashboardRecuperationFactory _fabrique;
    private static int _minutes;

    public RecuperationAdministrateurTests(DashboardRecuperationFactory fabrique) => _fabrique = fabrique;

    /// <summary>Session complète (mot de passe puis code) ; l'horloge avance à chaque connexion car un code ne sert qu'une fois.</summary>
    private async Task<HttpClient> ConnecterAsync()
    {
        var client = _fabrique.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        _fabrique.Horloge.Maintenant = new DateTimeOffset(2026, 10, 25, 8, 0, 0, TimeSpan.Zero).AddMinutes(Interlocked.Add(ref _minutes, 5));
        await AidesFormulaires.SaisirMotDePasseAsync(client);
        var code = CodeTotp.Calculer(DashboardDoubleAuthentificationFactory.Secret, _fabrique.Horloge.Maintenant);
        var verification = await AidesFormulaires.PosterAsync(client, "/Verification", new() { ["Code"] = code });
        Assert.Equal("/", verification.Headers.Location!.OriginalString);
        return client;
    }

    private static async Task<string> TexteAsync(HttpResponseMessage reponse) => WebUtility.HtmlDecode(await reponse.Content.ReadAsStringAsync());

    private Task<HttpResponseMessage> EnvoyerAsync(HttpClient client, string motif, bool identiteVerifiee)
    {
        var champs = new Dictionary<string, string> { ["Motif"] = motif };
        if (identiteVerifiee) champs["IdentiteVerifiee"] = "true";
        return AidesFormulaires.PosterAsync(client, Page, champs);
    }

    [Fact]
    public async Task Sans_session_la_page_renvoie_vers_la_connexion()
    {
        var client = _fabrique.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });

        var reponse = await client.GetAsync(Page);

        Assert.Equal(HttpStatusCode.Redirect, reponse.StatusCode);
        Assert.Contains("/Connexion", reponse.Headers.Location!.ToString());
    }

    [Fact]
    public async Task La_page_presente_le_compte_et_le_formulaire_sans_etre_gardee_en_cache()
    {
        var client = await ConnecterAsync();

        var reponse = await client.GetAsync(Page);

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        Assert.True(reponse.Headers.CacheControl?.NoStore);
        var texte = await TexteAsync(reponse);
        Assert.Contains("Directeur Issa", texte);
        Assert.Contains("Lycée Issa Korombé", texte);
        Assert.Contains("canal indépendant", texte);
    }

    [Fact]
    public async Task Sans_verification_d_identite_cochee_rien_n_est_envoye_a_l_api()
    {
        var client = await ConnecterAsync();
        var avant = _fabrique.Api.Requetes.Count;

        var reponse = await EnvoyerAsync(client, MotifValable, identiteVerifiee: false);

        Assert.Contains("Confirmez que l'identité du demandeur a été vérifiée", await TexteAsync(reponse));
        Assert.Equal(avant, _fabrique.Api.Requetes.Count);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  oubli  ")]
    public async Task Un_motif_vide_ou_trop_court_est_refuse_sans_appel(string motif)
    {
        var client = await ConnecterAsync();
        var avant = _fabrique.Api.Requetes.Count;

        var reponse = await EnvoyerAsync(client, motif, identiteVerifiee: true);

        Assert.Contains("10 caractères au moins", await TexteAsync(reponse));
        Assert.Equal(avant, _fabrique.Api.Requetes.Count);
    }

    [Fact]
    public async Task Un_motif_trop_long_est_refuse_sans_appel()
    {
        var client = await ConnecterAsync();
        var avant = _fabrique.Api.Requetes.Count;

        var reponse = await EnvoyerAsync(client, new string('a', 301), identiteVerifiee: true);

        Assert.Contains("ne doit pas dépasser 300 caractères", await TexteAsync(reponse));
        Assert.Equal(avant, _fabrique.Api.Requetes.Count);
    }

    [Fact]
    public async Task Une_demande_verifiee_affiche_une_fois_le_mot_de_passe_temporaire_et_signe_l_operateur()
    {
        var client = await ConnecterAsync();
        _fabrique.Api.Reponse = () => FausseApiRecuperation.MotDePasse("Kx7-Temporaire-Q4");

        var reponse = await EnvoyerAsync(client, MotifValable, identiteVerifiee: true);

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        Assert.True(reponse.Headers.CacheControl?.NoStore);
        var texte = await TexteAsync(reponse);
        Assert.Contains("Kx7-Temporaire-Q4", texte);
        Assert.Contains("affiché une seule fois", texte);
        var (requete, corps) = _fabrique.Api.Requetes[^1];
        Assert.Equal(HttpMethod.Post, requete.Method);
        Assert.Equal(
            $"https://api.exemple.test/api/etablissements/{FausseLectureAdministrateurs.EtablissementId}/administrateurs/{FausseLectureAdministrateurs.AdministrateurId}/reinitialisation-mot-de-passe",
            requete.RequestUri!.ToString());
        Assert.Equal(DashboardRecuperationFactory.CleApi, requete.Headers.GetValues("X-Cle-Dashboard-Etablissements").Single());
        var envoye = new Dictionary<string, string>(System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(corps)!, StringComparer.OrdinalIgnoreCase);
        Assert.Equal(MotifValable, envoye["Motif"]);
        Assert.Equal(DashboardFactory.NomUtilisateur, envoye["Operateur"]);

        // Revenir sur la page ne réaffiche jamais le mot de passe.
        Assert.DoesNotContain("Kx7-Temporaire-Q4", await TexteAsync(await client.GetAsync(Page)));
    }

    [Fact]
    public async Task Une_api_endormie_donne_un_message_clair_et_aucun_mot_de_passe()
    {
        var client = await ConnecterAsync();
        _fabrique.Api.Reponse = () => new HttpResponseMessage(HttpStatusCode.BadGateway);

        var texte = await TexteAsync(await EnvoyerAsync(client, MotifValable, identiteVerifiee: true));

        Assert.Contains("Le serveur GénieSchool ne répond pas pour le moment", texte);
        Assert.Contains("Aucun mot de passe n'a été créé", texte);
        Assert.DoesNotContain("502", texte);
    }

    [Fact]
    public async Task Un_compte_inconnu_ne_montre_pas_le_formulaire_et_n_appelle_pas_l_api()
    {
        var client = await ConnecterAsync();
        var avant = _fabrique.Api.Requetes.Count;
        var pageInconnue = $"/RecuperationAdministrateur/{FausseLectureAdministrateurs.EtablissementId}/{Guid.NewGuid()}";

        var page = await client.GetAsync(pageInconnue);
        var texte = await TexteAsync(page);
        var envoi = await AidesFormulaires.PosterAsync(client, pageInconnue,
            new() { ["Motif"] = MotifValable, ["IdentiteVerifiee"] = "true" }, htmlSource: await (await client.GetAsync(Page)).Content.ReadAsStringAsync());

        Assert.Contains("introuvable pour cet établissement", texte);
        Assert.DoesNotContain("Créer un mot de passe temporaire", texte);
        Assert.Contains("introuvable pour cet établissement", await TexteAsync(envoi));
        Assert.Equal(avant, _fabrique.Api.Requetes.Count);
    }
}

/// <summary>Le relais lui-même : traduction des réponses de l'Api en échecs compréhensibles, sans exception pour l'opérateur.</summary>
public class ServiceRelaisRecuperationAdministrateurTests
{
    private static (ServiceRelaisRecuperationAdministrateur service, FausseApiRecuperation api) Creer()
    {
        var api = new FausseApiRecuperation();
        var options = Options.Create(new OptionsApiDashboardEtablissements { UrlBase = "https://api.exemple.test", CleSecrete = "secret" });
        return (new ServiceRelaisRecuperationAdministrateur(new HttpClient(api), options), api);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, EchecRecuperation.CompteRefuse)]
    [InlineData(HttpStatusCode.NotFound, EchecRecuperation.CompteIntrouvable)]
    [InlineData(HttpStatusCode.Unauthorized, EchecRecuperation.ApiIndisponible)]
    [InlineData(HttpStatusCode.ServiceUnavailable, EchecRecuperation.ApiIndisponible)]
    public async Task Chaque_refus_de_l_api_devient_un_echec_nomme(HttpStatusCode statut, EchecRecuperation attendu)
    {
        var (service, api) = Creer();
        api.Reponse = () => new HttpResponseMessage(statut);

        var resultat = await service.ReinitialiserAsync(Guid.NewGuid(), Guid.NewGuid(), "Motif suffisamment long", "operateur", CancellationToken.None);

        Assert.Null(resultat.MotDePasse);
        Assert.Equal(attendu, resultat.Echec);
    }

    [Fact]
    public async Task Une_api_injoignable_n_est_jamais_rejouee()
    {
        var (service, api) = Creer();
        api.Reponse = () => throw new HttpRequestException("connexion refusée");

        var resultat = await service.ReinitialiserAsync(Guid.NewGuid(), Guid.NewGuid(), "Motif suffisamment long", "operateur", CancellationToken.None);

        Assert.Equal(EchecRecuperation.ApiIndisponible, resultat.Echec);
        Assert.Single(api.Requetes);
    }

    [Fact]
    public async Task Une_reponse_reussie_rend_le_mot_de_passe_et_son_expiration()
    {
        var (service, api) = Creer();
        api.Reponse = () => FausseApiRecuperation.MotDePasse("Temporaire-1");

        var resultat = await service.ReinitialiserAsync(Guid.NewGuid(), Guid.NewGuid(), "Motif suffisamment long", "operateur", CancellationToken.None);

        Assert.Equal(EchecRecuperation.Aucun, resultat.Echec);
        Assert.Equal("Temporaire-1", resultat.MotDePasse!.MotDePasseTemporaire);
        Assert.Equal(new DateTime(2026, 10, 26, 9, 0, 0, DateTimeKind.Utc), resultat.MotDePasse.ExpireLe.ToUniversalTime());
    }
}
