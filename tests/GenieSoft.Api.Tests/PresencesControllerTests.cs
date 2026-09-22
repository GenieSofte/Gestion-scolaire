using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Api.Tests;

[Collection("Api")]
public class PresencesControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public PresencesControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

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

    private async Task<(Guid EleveId, Guid ClasseId)> CreerEleveEtClasseAsync(HttpClient client, string suffixe)
    {
        var reponseStatutEleve = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"INSCRIT-{suffixe}", "Inscrit"));
        reponseStatutEleve.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatutEleve.Content.ReadFromJsonAsync<Guid>();

        var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi(
            $"MAT-{suffixe}", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutEleveId, null));
        reponseEleve.EnsureSuccessStatusCode();
        var eleveId = await reponseEleve.Content.ReadFromJsonAsync<Guid>();

        var reponseNiveau = await client.PostAsJsonAsync("/api/niveaux-classes", new CreerNiveauClasseRequeteApi($"6e-{suffixe}", Cycle.College));
        reponseNiveau.EnsureSuccessStatusCode();
        var niveauClasseId = await reponseNiveau.Content.ReadFromJsonAsync<Guid>();

        var reponseAnnee = await client.PostAsJsonAsync("/api/annees-scolaires", new CreerAnneeScolaireRequeteApi(
            $"2025-2026-{suffixe}", new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc)));
        reponseAnnee.EnsureSuccessStatusCode();
        var anneeScolaireId = await reponseAnnee.Content.ReadFromJsonAsync<Guid>();

        var reponseClasse = await client.PostAsJsonAsync("/api/classes", new CreerClasseRequeteApi(
            $"6e A {suffixe}", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General, null, null, null));
        reponseClasse.EnsureSuccessStatusCode();
        var classeId = await reponseClasse.Content.ReadFromJsonAsync<Guid>();

        return (eleveId, classeId);
    }

    [Fact]
    public async Task Creer_puis_Justifier_puis_Lister_reflete_le_nouveau_statut_de_justification()
    {
        var client = await ObtenirClientAuthentifieAsync("presences");
        var (eleveId, classeId) = await CreerEleveEtClasseAsync(client, "presences");

        var creation = await client.PostAsJsonAsync("/api/presences", new CreerPresenceRequeteApi(
            eleveId, classeId, DateTime.UtcNow.Date, StatutPresence.Absent, null));
        Assert.Equal(HttpStatusCode.Created, creation.StatusCode);
        var presenceId = await creation.Content.ReadFromJsonAsync<Guid>();

        var justification = await client.PostAsJsonAsync(
            $"/api/presences/{presenceId}/justifier", new JustifierPresenceRequeteApi(StatutJustification.Justifiee));
        Assert.Equal(HttpStatusCode.NoContent, justification.StatusCode);

        var liste = await client.GetFromJsonAsync<List<PresenceDtoTest>>("/api/presences");
        var presence = liste!.Single(p => p.Id == presenceId);
        Assert.Equal(StatutJustification.Justifiee, presence.JustificationStatut);
    }

    [Fact]
    public async Task Creer_puis_Modifier_puis_Lister_reflete_le_nouveau_statut_et_motif()
    {
        var client = await ObtenirClientAuthentifieAsync("presencesmod");
        var (eleveId, classeId) = await CreerEleveEtClasseAsync(client, "presencesmod");

        var creation = await client.PostAsJsonAsync("/api/presences", new CreerPresenceRequeteApi(
            eleveId, classeId, DateTime.UtcNow.Date, StatutPresence.Present, null));
        Assert.Equal(HttpStatusCode.Created, creation.StatusCode);
        var presenceId = await creation.Content.ReadFromJsonAsync<Guid>();

        var motif = await client.PostAsJsonAsync("/api/motifs-absence", new { Code = "MALADIE-MOD", Libelle = "Maladie" });
        motif.EnsureSuccessStatusCode();
        var motifId = await motif.Content.ReadFromJsonAsync<Guid>();

        var modification = await client.PutAsJsonAsync(
            $"/api/presences/{presenceId}", new ModifierPresenceRequeteApi(StatutPresence.Absent, motifId));
        Assert.Equal(HttpStatusCode.NoContent, modification.StatusCode);

        var liste = await client.GetFromJsonAsync<List<PresenceDtoTest>>("/api/presences");
        var presence = liste!.Single(p => p.Id == presenceId);
        Assert.Equal(StatutPresence.Absent, presence.Statut);
        Assert.Equal(motifId, presence.MotifAbsenceId);
    }

    private sealed record PresenceDtoTest(Guid Id, StatutPresence Statut, Guid? MotifAbsenceId, StatutJustification? JustificationStatut);
}
