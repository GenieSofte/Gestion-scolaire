using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Echeanciers.Queries.ObtenirEcheanciers;
using GenieSoft.Application.Paiements.Queries.ObtenirPaiements;
using GenieSoft.Application.Recus.Queries.ObtenirRecus;
using GenieSoft.Application.SynthesesFinancieres.Queries.ObtenirSynthesesFinancieres;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Api.Tests;

[Collection("Api")]
public class RecusControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public RecusControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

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

    private async Task<Guid> CreerPaiementEtRetournerRecuIdAsync(HttpClient client, string suffixe, decimal montantTotal, decimal montantPaiement)
    {
        var eleveId = await CreerEleveAsync(client, suffixe);

        var typeFraisId = await (await client.PostAsJsonAsync("/api/types-frais", new CreerTypeFraisRequeteApi($"Scolarité {suffixe}", null, true, true, null)))
            .Content.ReadFromJsonAsync<Guid>();
        var periodeFraisId = await (await client.PostAsJsonAsync("/api/periodes-frais", new CreerPeriodeFraisRequeteApi($"ANNUEL-{suffixe}", "Annuel")))
            .Content.ReadFromJsonAsync<Guid>();
        var modePaiementId = await (await client.PostAsJsonAsync("/api/modes-paiement", new CreerModePaiementRequeteApi($"ESPECES-{suffixe}", "Espèces")))
            .Content.ReadFromJsonAsync<Guid>();
        // Depuis le §153, un frais exige une année scolaire.
        (await client.PostAsJsonAsync("/api/annees-scolaires", new CreerAnneeScolaireRequeteApi(
            "2026-2027", new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc)))).EnsureSuccessStatusCode();
        var echeancierId = await (await client.PostAsJsonAsync("/api/echeanciers", new CreerEcheancierRequeteApi(eleveId, typeFraisId, periodeFraisId, montantTotal, null)))
            .Content.ReadFromJsonAsync<Guid>();

        await client.PostAsJsonAsync("/api/paiements", new CreerPaiementRequeteApi(
            eleveId, echeancierId, montantPaiement, DateTime.UtcNow, modePaiementId, null, $"REC-{suffixe}", null));

        var paiements = await (await client.GetAsync("/api/paiements")).Content.ReadFromJsonAsync<List<PaiementDto>>();
        return paiements!.Single(p => p.EleveId == eleveId).RecuId!.Value;
    }

    [Fact]
    public async Task Annuler_reintegre_leffet_sur_lecheancier_et_la_synthese()
    {
        var client = await ObtenirClientAuthentifieAsync("annuler-recu");
        var recuId = await CreerPaiementEtRetournerRecuIdAsync(client, "annuler-recu", 50000m, 20000m);

        var paiements = await (await client.GetAsync("/api/paiements")).Content.ReadFromJsonAsync<List<PaiementDto>>();
        var echeancierId = paiements!.Single().EcheancierId;
        var eleveId = paiements!.Single().EleveId;

        var reponseAnnulation = await client.PostAsJsonAsync($"/api/recus/{recuId}/annuler", new AnnulerRecuRequeteApi("Erreur de saisie"));
        reponseAnnulation.EnsureSuccessStatusCode();

        var recus = await (await client.GetAsync("/api/recus")).Content.ReadFromJsonAsync<List<RecuDto>>();
        var recu = recus!.Single(r => r.Id == recuId);
        Assert.True(recu.Annule);
        Assert.Equal("Erreur de saisie", recu.MotifAnnulation);

        var echeanciers = await (await client.GetAsync("/api/echeanciers")).Content.ReadFromJsonAsync<List<EcheancierDto>>();
        var echeancier = echeanciers!.Single(e => e.Id == echeancierId);
        Assert.Equal(0m, echeancier.MontantPaye);
        Assert.Equal(50000m, echeancier.Solde);

        var syntheses = await (await client.GetAsync("/api/syntheses-financieres")).Content.ReadFromJsonAsync<List<SyntheseFinanciereEleveDto>>();
        var synthese = syntheses!.Single(s => s.EleveId == eleveId);
        Assert.Equal(0m, synthese.TotalPaye);
        Assert.Equal(StatutPaiementEleve.AJour, synthese.StatutPaiement);
    }

    [Fact]
    public async Task Annuler_refuse_avec_400_un_recu_deja_annule()
    {
        var client = await ObtenirClientAuthentifieAsync("double-annulation");
        var recuId = await CreerPaiementEtRetournerRecuIdAsync(client, "double-annulation", 20000m, 20000m);

        var premiereAnnulation = await client.PostAsJsonAsync($"/api/recus/{recuId}/annuler", new AnnulerRecuRequeteApi("Première annulation"));
        premiereAnnulation.EnsureSuccessStatusCode();

        var deuxiemeAnnulation = await client.PostAsJsonAsync($"/api/recus/{recuId}/annuler", new AnnulerRecuRequeteApi("Deuxième tentative"));

        Assert.Equal(HttpStatusCode.BadRequest, deuxiemeAnnulation.StatusCode);
    }

    [Fact]
    public async Task Annuler_refuse_avec_400_sans_motif()
    {
        var client = await ObtenirClientAuthentifieAsync("annulation-sans-motif");
        var recuId = await CreerPaiementEtRetournerRecuIdAsync(client, "annulation-sans-motif", 20000m, 20000m);

        var reponse = await client.PostAsJsonAsync($"/api/recus/{recuId}/annuler", new AnnulerRecuRequeteApi(""));

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
    }
}
