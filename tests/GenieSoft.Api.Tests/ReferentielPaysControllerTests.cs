using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace GenieSoft.Api.Tests;

/// <summary>Fabrique dédiée au référentiel des pays (RAPPORT.md §127.10) : clé du dashboard et clé d'amorçage connues, limite
/// de débit haute. Même patron que EtablissementsSuspensionFactory.</summary>
public sealed class ReferentielPaysFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _conteneur = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("geniesoft_referentiel_pays_test")
        .WithUsername("geniesoft")
        .WithPassword("motdepasse_test")
        .Build();

    public static readonly Guid PaysNigerId = new("00000000-0000-0000-0001-000000000001");

    public const string CleDashboardDeTest = "cle-dashboard-etablissements-referentiel-pays";
    public const string CleAmorcageDeTest = "cle-amorcage-referentiel-pays";

    /// <summary>Établissement nigérien dont l'école a personnalisé le ministère : une modification de la fiche du pays ne doit
    /// pas l'écraser.</summary>
    public Guid EtablissementNigerId { get; private set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:PostgreSql", _conteneur.GetConnectionString());
        builder.UseSetting("Jwt:CleSecrete", "cle-de-test-suffisamment-longue-pour-hmac-sha256-0123456789");
        builder.UseSetting("Jwt:Emetteur", "GenieSoft.Api.Tests");
        builder.UseSetting("Jwt:Audience", "GenieSoft.Tests");
        builder.UseSetting("DashboardEtablissements:CleSecrete", CleDashboardDeTest);
        builder.UseSetting("Amorcage:CleSecrete", CleAmorcageDeTest);
        builder.UseSetting("LimitationDebit:DashboardEtablissements:PermitLimit", "1000");
        builder.UseSetting("LimitationDebit:Amorcage:PermitLimit", "1000");

        builder.ConfigureServices(services =>
        {
            var descripteur = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<GenieSoftDbContext>));
            if (descripteur is not null)
                services.Remove(descripteur);

            services.AddDbContext<GenieSoftDbContext>(options => options.UseNpgsql(_conteneur.GetConnectionString()));
        });
    }

    public async Task InitializeAsync()
    {
        await _conteneur.StartAsync();

        using var portee = Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        await contexte.Database.MigrateAsync();

        var niger = await contexte.Pays.SingleAsync(p => p.Id == PaysNigerId);
        var etablissement = new Etablissement(PaysNigerId, "École ReferentielPaysTests", Secteur.Public);
        etablissement.AppliquerPays(niger, initialiserMentions: true, DateTime.UtcNow);
        etablissement.ModifierMentionsOfficielles("République du Niger", null, "Ministère choisi par l'école", null, "D.R.E.S / Tahoua", DateTime.UtcNow);
        contexte.Etablissements.Add(etablissement);
        await contexte.SaveChangesAsync();

        EtablissementNigerId = etablissement.Id;
    }

    async Task IAsyncLifetime.DisposeAsync() => await _conteneur.DisposeAsync();
}

[CollectionDefinition("ReferentielPays")]
public sealed class ReferentielPaysCollection : ICollectionFixture<ReferentielPaysFactory>
{
}

[Collection("ReferentielPays")]
public class ReferentielPaysControllerTests
{
    private readonly ReferentielPaysFactory _fabrique;

    public ReferentielPaysControllerTests(ReferentielPaysFactory fabrique) => _fabrique = fabrique;

    private static object Fiche(string nom = "Mali", string intitule = "République du Mali", string[]? regions = null) => new
    {
        Nom = nom,
        IntituleEtat = intitule,
        DeviseNationale = "Un peuple – Un but – Une foi",
        CouleursDrapeau = "#14B53A;#FCD116;#CE1126",
        MinistereEducation = "Ministère de l'Éducation nationale",
        MinistereEnseignementProfessionnel = (string?)null,
        LibelleDirectionRegionale = "AE",
        Regions = regions ?? ["Bamako", "Kayes"],
        Devise = "XOF",
        LangueOfficielle = "Français",
        OrganismeExamens = "DEC",
    };

    private static HttpRequestMessage Requete(HttpMethod methode, string url, string? cle, object? corps = null, string entete = "X-Cle-Dashboard-Etablissements")
    {
        var requete = new HttpRequestMessage(methode, url);
        if (corps is not null)
            requete.Content = JsonContent.Create(corps);
        if (cle is not null)
            requete.Headers.Add(entete, cle);
        return requete;
    }

    private static async Task<string> Erreur(HttpResponseMessage reponse)
    {
        using var json = JsonDocument.Parse(await reponse.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("erreur").GetString()!;
    }

    [Fact]
    public async Task Creer_sans_cle_retourne_401()
    {
        var reponse = await _fabrique.CreateClient().SendAsync(
            Requete(HttpMethod.Post, "/api/referentiel-pays", cle: null, new { Code = "BF", Fiche = Fiche("Burkina Faso", "Burkina Faso") }));

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }

    [Fact]
    public async Task Creer_avec_la_bonne_cle_ajoute_le_pays()
    {
        var reponse = await _fabrique.CreateClient().SendAsync(
            Requete(HttpMethod.Post, "/api/referentiel-pays", ReferentielPaysFactory.CleDashboardDeTest, new { Code = "ml", Fiche = Fiche() }));

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        using var portee = _fabrique.Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        var mali = await contexte.Pays.AsNoTracking().SingleAsync(p => p.Code == "ML");
        Assert.Equal("République du Mali", mali.IntituleEtat);
        Assert.Equal(["Bamako", "Kayes"], mali.ListeRegions);
    }

    [Fact]
    public async Task Creer_un_code_deja_pris_retourne_409_avec_un_message_clair()
    {
        var reponse = await _fabrique.CreateClient().SendAsync(
            Requete(HttpMethod.Post, "/api/referentiel-pays", ReferentielPaysFactory.CleDashboardDeTest, new { Code = "NE", Fiche = Fiche("Niger", "République du Niger") }));

        Assert.Equal(HttpStatusCode.Conflict, reponse.StatusCode);
        Assert.Contains("« NE » existe déjà", await Erreur(reponse));
    }

    [Fact]
    public async Task Creer_une_fiche_incomplete_retourne_400_avec_les_messages_de_chaque_champ()
    {
        var reponse = await _fabrique.CreateClient().SendAsync(
            Requete(HttpMethod.Post, "/api/referentiel-pays", ReferentielPaysFactory.CleDashboardDeTest,
                new { Code = "SN", Fiche = Fiche(nom: "", intitule: "", regions: ["Dakar", "dakar"]) }));

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
        var erreur = await Erreur(reponse);
        Assert.Contains("Le nom du pays est obligatoire.", erreur);
        Assert.Contains("L'intitulé officiel de l'État est obligatoire", erreur);
        Assert.Contains("La région « Dakar » figure plusieurs fois dans la liste.", erreur);
    }

    [Fact]
    public async Task Modifier_reporte_la_fiche_sur_les_etablissements_sans_toucher_a_leurs_mentions()
    {
        var fiche = new
        {
            Nom = "Niger",
            IntituleEtat = "République du Niger",
            DeviseNationale = "Fraternité – Travail – Progrès",
            CouleursDrapeau = "#E05206;#FFFFFF;#0DB02B",
            MinistereEducation = "Ministère de l'Éducation Nationale",
            MinistereEnseignementProfessionnel = "Ministère de l'Enseignement Professionnel et Technique",
            LibelleDirectionRegionale = "D.R.E.S",
            Regions = new[] { "Agadez", "Diffa", "Dosso", "Maradi", "Niamey", "Tahoua", "Tillabéri", "Zinder", "Nouvelle région" },
            Devise = "XOF",
            LangueOfficielle = "Français",
            OrganismeExamens = "OBEECS",
        };

        var reponse = await _fabrique.CreateClient().SendAsync(
            Requete(HttpMethod.Put, "/api/referentiel-pays/ne", ReferentielPaysFactory.CleDashboardDeTest, fiche));

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        using var json = JsonDocument.Parse(await reponse.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.GetProperty("etablissementsMisAJour").GetInt32() >= 1);

        using var portee = _fabrique.Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        var ecole = await contexte.Etablissements.AsNoTracking().SingleAsync(e => e.Id == _fabrique.EtablissementNigerId);
        Assert.Contains("Nouvelle région", ecole.ListeRegionsPays);
        Assert.Equal("Ministère choisi par l'école", ecole.MinistereGeneral);
    }

    [Fact]
    public async Task Modifier_un_pays_inconnu_retourne_404()
    {
        var reponse = await _fabrique.CreateClient().SendAsync(
            Requete(HttpMethod.Put, "/api/referentiel-pays/ZZ", ReferentielPaysFactory.CleDashboardDeTest, Fiche("Inconnu", "République inconnue")));

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
    }

    [Fact]
    public async Task Liste_pour_l_amorcage_exige_la_cle_d_amorcage()
    {
        var client = _fabrique.CreateClient();

        var sansCle = await client.SendAsync(Requete(HttpMethod.Get, "/api/amorcage/pays", cle: null));
        var avecCle = await client.SendAsync(
            Requete(HttpMethod.Get, "/api/amorcage/pays", ReferentielPaysFactory.CleAmorcageDeTest, entete: "X-Cle-Amorcage"));

        Assert.Equal(HttpStatusCode.Unauthorized, sansCle.StatusCode);
        Assert.Equal(HttpStatusCode.OK, avecCle.StatusCode);
        using var json = JsonDocument.Parse(await avecCle.Content.ReadAsStringAsync());
        Assert.Contains(json.RootElement.EnumerateArray(), p => p.GetProperty("code").GetString() == "NE");
    }
}
