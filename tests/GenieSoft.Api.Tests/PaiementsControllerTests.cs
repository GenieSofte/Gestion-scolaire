using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Echeanciers.Queries.ObtenirEcheanciers;
using GenieSoft.Application.SynthesesFinancieres.Queries.ObtenirSynthesesFinancieres;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Api.Tests;

[Collection("Api")]
public class PaiementsControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public PaiementsControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

    private async Task<HttpClient> ObtenirClientAuthentifieAsync(string suffixe)
    {
        var client = _fabrique.CreateClient();

        var requeteAmorcage = new HttpRequestMessage(HttpMethod.Post, "/api/amorcage/etablissement")
        {
            Content = JsonContent.Create(new AmorcerEtablissementCommand(
                "NE", $"École {suffixe}", Secteur.Public, $"admin.{suffixe}", "MotDePasseSolide123!", "Administrateur de Test"))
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

    private async Task<Guid> CreerEleveAsync(HttpClient client, string suffixe)
    {
        var reponseStatutEleve = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"INSCRIT-{suffixe}", "Inscrit"));
        reponseStatutEleve.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatutEleve.Content.ReadFromJsonAsync<Guid>();

        var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi(
            $"MAT-{suffixe}", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutEleveId, null));
        reponseEleve.EnsureSuccessStatusCode();
        return await reponseEleve.Content.ReadFromJsonAsync<Guid>();
    }

    private async Task<(Guid echeancierId, Guid eleveId, Guid modePaiementId)> CreerScenarioAsync(HttpClient client, string suffixe, decimal montantTotal)
    {
        var eleveId = await CreerEleveAsync(client, suffixe);

        var reponseTypeFrais = await client.PostAsJsonAsync("/api/types-frais", new CreerTypeFraisRequeteApi($"Scolarité {suffixe}", null, true, true, null));
        reponseTypeFrais.EnsureSuccessStatusCode();
        var typeFraisId = await reponseTypeFrais.Content.ReadFromJsonAsync<Guid>();

        var reponsePeriodeFrais = await client.PostAsJsonAsync("/api/periodes-frais", new CreerPeriodeFraisRequeteApi($"ANNUEL-{suffixe}", "Annuel"));
        reponsePeriodeFrais.EnsureSuccessStatusCode();
        var periodeFraisId = await reponsePeriodeFrais.Content.ReadFromJsonAsync<Guid>();

        var reponseModePaiement = await client.PostAsJsonAsync("/api/modes-paiement", new CreerModePaiementRequeteApi($"ESPECES-{suffixe}", "Espèces"));
        reponseModePaiement.EnsureSuccessStatusCode();
        var modePaiementId = await reponseModePaiement.Content.ReadFromJsonAsync<Guid>();

        // Depuis le §153, un frais exige une année scolaire.
        (await client.PostAsJsonAsync("/api/annees-scolaires", new CreerAnneeScolaireRequeteApi(
            "2026-2027", new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc)))).EnsureSuccessStatusCode();
        var reponseEcheancier = await client.PostAsJsonAsync("/api/echeanciers", new CreerEcheancierRequeteApi(eleveId, typeFraisId, periodeFraisId, montantTotal, null));
        reponseEcheancier.EnsureSuccessStatusCode();
        var echeancierId = await reponseEcheancier.Content.ReadFromJsonAsync<Guid>();

        return (echeancierId, eleveId, modePaiementId);
    }

    [Fact]
    public async Task Creer_paiement_partiel_genere_un_recu_et_met_a_jour_echeancier_et_synthese()
    {
        var client = await ObtenirClientAuthentifieAsync("paiement-partiel");
        var (echeancierId, eleveId, modePaiementId) = await CreerScenarioAsync(client, "paiement-partiel", 50000m);

        var reponsePaiement = await client.PostAsJsonAsync("/api/paiements", new CreerPaiementRequeteApi(
            eleveId, echeancierId, 20000m, DateTime.UtcNow, modePaiementId, "TXN-1", "REC-0001", "Frais de scolarité"));
        reponsePaiement.EnsureSuccessStatusCode();

        var echeanciers = await (await client.GetAsync("/api/echeanciers")).Content.ReadFromJsonAsync<List<EcheancierDto>>();
        var echeancier = echeanciers!.Single(e => e.Id == echeancierId);
        Assert.Equal(20000m, echeancier.MontantPaye);
        Assert.Equal(30000m, echeancier.Solde);
        Assert.Equal(StatutEcheancier.Actif, echeancier.Statut);

        var syntheses = await (await client.GetAsync("/api/syntheses-financieres")).Content.ReadFromJsonAsync<List<SyntheseFinanciereEleveDto>>();
        var synthese = syntheses!.Single(s => s.EleveId == eleveId);
        Assert.Equal(50000m, synthese.TotalDu);
        Assert.Equal(20000m, synthese.TotalPaye);
        Assert.Equal(30000m, synthese.SoldeRestant);
        Assert.Equal(StatutPaiementEleve.Partiel, synthese.StatutPaiement);
    }

    [Fact]
    public async Task Creer_paiement_qui_solde_totalement_lecheancier_passe_le_statut_a_Solde()
    {
        var client = await ObtenirClientAuthentifieAsync("paiement-solde");
        var (echeancierId, eleveId, modePaiementId) = await CreerScenarioAsync(client, "paiement-solde", 10000m);

        var reponsePaiement = await client.PostAsJsonAsync("/api/paiements", new CreerPaiementRequeteApi(
            eleveId, echeancierId, 10000m, DateTime.UtcNow, modePaiementId, null, "REC-0002", null));
        reponsePaiement.EnsureSuccessStatusCode();

        var echeanciers = await (await client.GetAsync("/api/echeanciers")).Content.ReadFromJsonAsync<List<EcheancierDto>>();
        Assert.Equal(StatutEcheancier.Solde, echeanciers!.Single(e => e.Id == echeancierId).Statut);

        var syntheses = await (await client.GetAsync("/api/syntheses-financieres")).Content.ReadFromJsonAsync<List<SyntheseFinanciereEleveDto>>();
        Assert.Equal(StatutPaiementEleve.Solde, syntheses!.Single(s => s.EleveId == eleveId).StatutPaiement);
    }

    [Fact]
    public async Task Creer_paiement_refuse_un_surpaiement_avec_400()
    {
        var client = await ObtenirClientAuthentifieAsync("surpaiement");
        var (echeancierId, eleveId, modePaiementId) = await CreerScenarioAsync(client, "surpaiement", 10000m);

        var reponsePaiement = await client.PostAsJsonAsync("/api/paiements", new CreerPaiementRequeteApi(
            eleveId, echeancierId, 10001m, DateTime.UtcNow, modePaiementId, null, "REC-0003", null));

        Assert.Equal(HttpStatusCode.BadRequest, reponsePaiement.StatusCode);

        var echeanciers = await (await client.GetAsync("/api/echeanciers")).Content.ReadFromJsonAsync<List<EcheancierDto>>();
        Assert.Equal(0m, echeanciers!.Single(e => e.Id == echeancierId).MontantPaye);
    }

    [Fact]
    public async Task Creer_paiement_refuse_avec_404_un_echeancier_dun_autre_etablissement()
    {
        var clientProprietaire = await ObtenirClientAuthentifieAsync("paiement-proprietaire");
        var (echeancierId, _, _) = await CreerScenarioAsync(clientProprietaire, "paiement-proprietaire", 10000m);

        var clientAutre = await ObtenirClientAuthentifieAsync("paiement-autre");
        var eleveAutre = await CreerEleveAsync(clientAutre, "paiement-autre");
        var reponseModePaiement = await clientAutre.PostAsJsonAsync("/api/modes-paiement", new CreerModePaiementRequeteApi("ESPECES-autre", "Espèces"));
        var modePaiementAutre = await reponseModePaiement.Content.ReadFromJsonAsync<Guid>();

        var reponsePaiement = await clientAutre.PostAsJsonAsync("/api/paiements", new CreerPaiementRequeteApi(
            eleveAutre, echeancierId, 1000m, DateTime.UtcNow, modePaiementAutre, null, "REC-0004", null));

        Assert.Equal(HttpStatusCode.NotFound, reponsePaiement.StatusCode);
    }
}
