using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.SessionsExamen.Queries.ObtenirCandidatsSession;
using GenieSoft.Application.SessionsExamen.Queries.ObtenirSessionsExamen;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Api.Tests;

[Collection("Api")]
public class SessionsExamenControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public SessionsExamenControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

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

    /// <summary>Audit §59 : le niveau de la classe créée doit désormais être
    /// associé au même type d'examen que celui utilisé par l'appelant pour
    /// créer sa session (CreerSessionExamenHandler revérifie ce lien côté
    /// serveur) — sinon la création de session serait refusée avec 400.</summary>
    private async Task<(Guid EleveId, Guid ClasseId, Guid AnneeScolaireId)> CreerEleveClasseEtInscriptionAsync(HttpClient client, string suffixe, TypeExamen typeExamenAssocie)
    {
        var reponseStatutEleve = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"INSCRIT-{suffixe}", "Inscrit"));
        reponseStatutEleve.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatutEleve.Content.ReadFromJsonAsync<Guid>();

        var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi(
            $"MAT-{suffixe}", "Fatima", "Souley", new DateTime(2010, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutEleveId, null));
        reponseEleve.EnsureSuccessStatusCode();
        var eleveId = await reponseEleve.Content.ReadFromJsonAsync<Guid>();

        var reponseNiveau = await client.PostAsJsonAsync("/api/niveaux-classes", new CreerNiveauClasseRequeteApi($"3e-{suffixe}", Cycle.College, typeExamenAssocie));
        reponseNiveau.EnsureSuccessStatusCode();
        var niveauClasseId = await reponseNiveau.Content.ReadFromJsonAsync<Guid>();

        var reponseAnnee = await client.PostAsJsonAsync("/api/annees-scolaires", new CreerAnneeScolaireRequeteApi(
            $"2026-2027-{suffixe}", new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 7, 1, 0, 0, 0, DateTimeKind.Utc)));
        reponseAnnee.EnsureSuccessStatusCode();
        var anneeScolaireId = await reponseAnnee.Content.ReadFromJsonAsync<Guid>();

        var reponseClasse = await client.PostAsJsonAsync("/api/classes", new CreerClasseRequeteApi(
            $"3ème A {suffixe}", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General, null, null, null));
        reponseClasse.EnsureSuccessStatusCode();
        var classeId = await reponseClasse.Content.ReadFromJsonAsync<Guid>();

        var reponseInscription = await client.PostAsJsonAsync("/api/inscriptions", new CreerInscriptionRequeteApi(
            eleveId, anneeScolaireId, classeId, TypeInscription.Nouvelle));
        reponseInscription.EnsureSuccessStatusCode();

        return (eleveId, classeId, anneeScolaireId);
    }

    [Fact]
    public async Task ParcoursComplet_creer_exporter_convoquer_enregistrer_resultat_reflete_letat_final()
    {
        var client = await ObtenirClientAuthentifieAsync("sessionsexamen");
        var (eleveId, classeId, anneeScolaireId) = await CreerEleveClasseEtInscriptionAsync(client, "sessionsexamen", TypeExamen.Bepc);

        var creation = await client.PostAsJsonAsync("/api/sessions-examen", new CreerSessionExamenRequeteApi(
            TypeExamen.Bepc, anneeScolaireId, [classeId]));
        Assert.Equal(HttpStatusCode.Created, creation.StatusCode);
        var sessionId = await creation.Content.ReadFromJsonAsync<Guid>();

        var candidatsInitiaux = await client.GetFromJsonAsync<List<CandidatExamenDto>>($"/api/sessions-examen/{sessionId}/candidats");
        var candidat = Assert.Single(candidatsInitiaux!);
        Assert.Equal(eleveId, candidat.EleveId);
        Assert.Equal(ResultatExamen.EnAttente, candidat.Resultat);

        var listeAvantTransmission = await client.GetFromJsonAsync<List<SessionExamenDto>>("/api/sessions-examen");
        Assert.Equal(EtapeSessionExamen.ListeConstituee, listeAvantTransmission!.Single(s => s.Id == sessionId).Etape);

        var export = await client.PostAsync($"/api/sessions-examen/{sessionId}/exporter", null);
        Assert.Equal(HttpStatusCode.NoContent, export.StatusCode);

        var convocation = await client.PostAsync($"/api/sessions-examen/{sessionId}/convoquer", null);
        Assert.Equal(HttpStatusCode.NoContent, convocation.StatusCode);

        var resultat = await client.PostAsJsonAsync(
            $"/api/sessions-examen/{sessionId}/candidats/{candidat.Id}/resultat", new EnregistrerResultatCandidatRequeteApi(ResultatExamen.Admis));
        Assert.Equal(HttpStatusCode.NoContent, resultat.StatusCode);

        var listeFinale = await client.GetFromJsonAsync<List<SessionExamenDto>>("/api/sessions-examen");
        Assert.Equal(EtapeSessionExamen.ResultatsRecus, listeFinale!.Single(s => s.Id == sessionId).Etape);

        var candidatsFinaux = await client.GetFromJsonAsync<List<CandidatExamenDto>>($"/api/sessions-examen/{sessionId}/candidats");
        Assert.Equal(ResultatExamen.Admis, candidatsFinaux!.Single().Resultat);
    }

    [Fact]
    public async Task EnregistrerResultat_refuse_avant_que_les_candidats_soient_convoques()
    {
        var client = await ObtenirClientAuthentifieAsync("sessionsexamenrefus");
        var (_, classeId, anneeScolaireId) = await CreerEleveClasseEtInscriptionAsync(client, "sessionsexamenrefus", TypeExamen.Baccalaureat);

        var creation = await client.PostAsJsonAsync("/api/sessions-examen", new CreerSessionExamenRequeteApi(
            TypeExamen.Baccalaureat, anneeScolaireId, [classeId]));
        creation.EnsureSuccessStatusCode();
        var sessionId = await creation.Content.ReadFromJsonAsync<Guid>();
        var candidats = await client.GetFromJsonAsync<List<CandidatExamenDto>>($"/api/sessions-examen/{sessionId}/candidats");
        var candidatId = candidats!.Single().Id;

        var resultat = await client.PostAsJsonAsync(
            $"/api/sessions-examen/{sessionId}/candidats/{candidatId}/resultat", new EnregistrerResultatCandidatRequeteApi(ResultatExamen.Admis));

        Assert.Equal(HttpStatusCode.BadRequest, resultat.StatusCode);
    }
}
