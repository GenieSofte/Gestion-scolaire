using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Evaluations.Queries.ObtenirEvaluations;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Api.Tests;

[Collection("Api")]
public class EvaluationsControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public EvaluationsControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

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

    private async Task<Guid> CreerEvaluationAsync(HttpClient client, string suffixe)
    {
        var reponseNiveau = await client.PostAsJsonAsync("/api/niveaux-classes", new CreerNiveauClasseRequeteApi("6ème", Cycle.College));
        reponseNiveau.EnsureSuccessStatusCode();
        var niveauClasseId = await reponseNiveau.Content.ReadFromJsonAsync<Guid>();

        var reponseAnnee = await client.PostAsJsonAsync("/api/annees-scolaires", new CreerAnneeScolaireRequeteApi(
            "2026-2027", new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc)));
        reponseAnnee.EnsureSuccessStatusCode();
        var anneeScolaireId = await reponseAnnee.Content.ReadFromJsonAsync<Guid>();

        var reponseClasse = await client.PostAsJsonAsync("/api/classes", new CreerClasseRequeteApi(
            $"6ème {suffixe}", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General, null, null, null));
        reponseClasse.EnsureSuccessStatusCode();
        var classeId = await reponseClasse.Content.ReadFromJsonAsync<Guid>();

        var reponseMatiere = await client.PostAsJsonAsync("/api/matieres", new CreerMatiereRequeteApi($"Mathématiques {suffixe}", null));
        reponseMatiere.EnsureSuccessStatusCode();
        var matiereId = await reponseMatiere.Content.ReadFromJsonAsync<Guid>();

        var reponseStatutEnseignant = await client.PostAsJsonAsync("/api/statuts-enseignants", new CreerStatutEnseignantRequeteApi($"TITU-{suffixe}", "Titulaire"));
        reponseStatutEnseignant.EnsureSuccessStatusCode();
        var statutEnseignantId = await reponseStatutEnseignant.Content.ReadFromJsonAsync<Guid>();

        var reponseEnseignant = await client.PostAsJsonAsync("/api/enseignants", new CreerEnseignantRequeteApi("Amadou", "Ibrahim", statutEnseignantId, null, null, null, null, null, MatiereIds: [matiereId]));
        reponseEnseignant.EnsureSuccessStatusCode();
        var enseignantId = await reponseEnseignant.Content.ReadFromJsonAsync<Guid>();
        (await client.PostAsJsonAsync("/api/affectations-enseignants", new CreerAffectationEnseignantRequeteApi(enseignantId, classeId, matiereId, anneeScolaireId, null, null, false))).EnsureSuccessStatusCode(); // Travail 23 : évaluation et créneau exigent l'affectation

        var reponseTypeEvaluation = await client.PostAsJsonAsync("/api/types-evaluation", new CreerTypeEvaluationRequeteApi($"DEVOIR-{suffixe}", "Devoir"));
        reponseTypeEvaluation.EnsureSuccessStatusCode();
        var typeEvaluationId = await reponseTypeEvaluation.Content.ReadFromJsonAsync<Guid>();

        var reponsePeriode = await client.PostAsJsonAsync("/api/periodes-notation", new CreerPeriodeNotationRequeteApi(
            anneeScolaireId, "1er trimestre", new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc)));
        reponsePeriode.EnsureSuccessStatusCode();
        var periodeId = await reponsePeriode.Content.ReadFromJsonAsync<Guid>();

        var reponseEvaluation = await client.PostAsJsonAsync("/api/evaluations", new CreerEvaluationRequeteApi(
            periodeId, classeId, matiereId, enseignantId, typeEvaluationId, "Devoir n°1",
            new DateTime(2026, 9, 10, 0, 0, 0, DateTimeKind.Utc), 20, 1));
        reponseEvaluation.EnsureSuccessStatusCode();
        return await reponseEvaluation.Content.ReadFromJsonAsync<Guid>();
    }

    [Fact]
    public async Task Soumettre_puis_Valider_change_le_statut_dans_la_liste()
    {
        var client = await ObtenirClientAuthentifieAsync("eval1");
        var evaluationId = await CreerEvaluationAsync(client, "eval1");

        var reponseSoumettre = await client.PostAsync($"/api/evaluations/{evaluationId}/soumettre", null);
        Assert.Equal(HttpStatusCode.NoContent, reponseSoumettre.StatusCode);

        var reponseValider = await client.PostAsync($"/api/evaluations/{evaluationId}/valider", null);
        Assert.Equal(HttpStatusCode.NoContent, reponseValider.StatusCode);

        var reponseListe = await client.GetAsync("/api/evaluations");
        reponseListe.EnsureSuccessStatusCode();
        var evaluations = await reponseListe.Content.ReadFromJsonAsync<List<EvaluationDto>>();
        var evaluation = Assert.Single(evaluations!);
        Assert.Equal(StatutEvaluation.Validee, evaluation.Statut);
    }

    [Fact]
    public async Task Valider_refuse_avec_400_si_levaluation_est_encore_en_brouillon()
    {
        var client = await ObtenirClientAuthentifieAsync("eval2");
        var evaluationId = await CreerEvaluationAsync(client, "eval2");

        var reponseValider = await client.PostAsync($"/api/evaluations/{evaluationId}/valider", null);

        Assert.Equal(HttpStatusCode.BadRequest, reponseValider.StatusCode);
    }
}
