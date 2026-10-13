using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Appareils.Queries.ObtenirAppareils;
using GenieSoft.Application.JournauxConflit.Queries.ObtenirJournauxConflit;
using GenieSoft.Application.JournauxSynchronisation.Queries.ObtenirJournauxSynchronisation;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Api.Tests;

[Collection("Api")]
public class SynchronisationControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public SynchronisationControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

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

    private async Task<Guid> CreerAppareilAsync(HttpClient client, string suffixe)
    {
        var appareilId = Guid.NewGuid();
        var reponse = await client.PostAsJsonAsync("/api/appareils", new CreerAppareilRequeteApi(appareilId, $"Tablette {suffixe}", "android"));
        reponse.EnsureSuccessStatusCode();
        var idRenvoye = await reponse.Content.ReadFromJsonAsync<Guid>();
        Assert.Equal(appareilId, idRenvoye);   // le serveur réutilise l'id fourni, n'en génère plus un second
        return appareilId;
    }

    [Fact]
    public async Task Terminer_une_synchronisation_met_a_jour_le_journal_et_la_derniere_sync_de_lappareil()
    {
        var client = await ObtenirClientAuthentifieAsync("sync-terminer");
        var appareilId = await CreerAppareilAsync(client, "sync-terminer");

        var reponseCommencer = await client.PostAsJsonAsync("/api/journaux-synchronisation/commencer", new CommencerSynchronisationRequeteApi(appareilId));
        reponseCommencer.EnsureSuccessStatusCode();
        var journalId = await reponseCommencer.Content.ReadFromJsonAsync<Guid>();

        var reponseTerminer = await client.PostAsJsonAsync(
            $"/api/journaux-synchronisation/{journalId}/terminer", new TerminerSynchronisationRequeteApi(12, 7));
        Assert.Equal(HttpStatusCode.NoContent, reponseTerminer.StatusCode);

        var journaux = await client.GetFromJsonAsync<List<JournalSynchronisationDto>>($"/api/journaux-synchronisation?appareilId={appareilId}");
        var journal = journaux!.Single(j => j.Id == journalId);
        Assert.Equal(StatutSynchronisation.Terminee, journal.Statut);
        Assert.Equal(12, journal.EnregistrementsPousses);
        Assert.Equal(7, journal.EnregistrementsTires);

        var appareils = await client.GetFromJsonAsync<List<AppareilDto>>("/api/appareils");
        var appareil = appareils!.Single(a => a.Id == appareilId);
        Assert.NotNull(appareil.DerniereSync);
    }

    [Fact]
    public async Task Echouer_une_synchronisation_ne_met_pas_a_jour_la_derniere_sync_de_lappareil()
    {
        var client = await ObtenirClientAuthentifieAsync("sync-echouer");
        var appareilId = await CreerAppareilAsync(client, "sync-echouer");

        var reponseCommencer = await client.PostAsJsonAsync("/api/journaux-synchronisation/commencer", new CommencerSynchronisationRequeteApi(appareilId));
        var journalId = await reponseCommencer.Content.ReadFromJsonAsync<Guid>();

        var reponseEchouer = await client.PostAsync($"/api/journaux-synchronisation/{journalId}/echouer", content: null);
        Assert.Equal(HttpStatusCode.NoContent, reponseEchouer.StatusCode);

        var journaux = await client.GetFromJsonAsync<List<JournalSynchronisationDto>>($"/api/journaux-synchronisation?appareilId={appareilId}");
        Assert.Equal(StatutSynchronisation.Echouee, journaux!.Single(j => j.Id == journalId).Statut);

        var appareils = await client.GetFromJsonAsync<List<AppareilDto>>("/api/appareils");
        Assert.Null(appareils!.Single(a => a.Id == appareilId).DerniereSync);
    }

    [Fact]
    public async Task Terminer_refuse_avec_400_une_synchronisation_deja_terminee()
    {
        var client = await ObtenirClientAuthentifieAsync("sync-double-terminer");
        var appareilId = await CreerAppareilAsync(client, "sync-double-terminer");
        var reponseCommencer = await client.PostAsJsonAsync("/api/journaux-synchronisation/commencer", new CommencerSynchronisationRequeteApi(appareilId));
        var journalId = await reponseCommencer.Content.ReadFromJsonAsync<Guid>();
        (await client.PostAsJsonAsync($"/api/journaux-synchronisation/{journalId}/terminer", new TerminerSynchronisationRequeteApi(1, 1))).EnsureSuccessStatusCode();

        var deuxiemeTerminer = await client.PostAsJsonAsync($"/api/journaux-synchronisation/{journalId}/terminer", new TerminerSynchronisationRequeteApi(2, 2));

        Assert.Equal(HttpStatusCode.BadRequest, deuxiemeTerminer.StatusCode);
    }

    [Fact]
    public async Task Creer_puis_changer_statut_dun_conflit_renseigne_resolu_par_et_resolu_le()
    {
        var client = await ObtenirClientAuthentifieAsync("conflit");
        var appareilId = await CreerAppareilAsync(client, "conflit");

        var reponseCreer = await client.PostAsJsonAsync("/api/journaux-conflit", new CreerJournalConflitRequeteApi(
            "eleve", Guid.NewGuid(), appareilId, null, "{\"champ\":\"nom\"}"));
        reponseCreer.EnsureSuccessStatusCode();
        var conflitId = await reponseCreer.Content.ReadFromJsonAsync<Guid>();

        var reponseChanger = await client.PostAsJsonAsync(
            $"/api/journaux-conflit/{conflitId}/changer-statut", new ChangerStatutJournalConflitRequeteApi(StatutConflit.Resolu));
        Assert.Equal(HttpStatusCode.NoContent, reponseChanger.StatusCode);

        var conflits = await client.GetFromJsonAsync<List<JournalConflitDto>>("/api/journaux-conflit?statut=Resolu");
        var conflit = conflits!.Single(c => c.Id == conflitId);
        Assert.Equal(StatutConflit.Resolu, conflit.Statut);
        Assert.NotNull(conflit.ResoluLe);
        Assert.NotNull(conflit.ResoluParId);
    }

    [Fact]
    public async Task Creer_conflit_refuse_avec_404_un_appareil_source_dun_autre_etablissement()
    {
        var clientProprietaire = await ObtenirClientAuthentifieAsync("conflit-proprietaire");
        var appareilProprietaire = await CreerAppareilAsync(clientProprietaire, "conflit-proprietaire");

        var clientAutre = await ObtenirClientAuthentifieAsync("conflit-autre");

        var reponse = await clientAutre.PostAsJsonAsync("/api/journaux-conflit", new CreerJournalConflitRequeteApi(
            "eleve", Guid.NewGuid(), appareilProprietaire, null, null));

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
    }
}
