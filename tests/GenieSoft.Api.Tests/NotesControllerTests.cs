using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Notes.Queries.ObtenirNotes;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Api.Tests;

[Collection("Api")]
public class NotesControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public NotesControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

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

    private async Task<(Guid evaluationId, Guid eleveId)> CreerEvaluationEtEleveAsync(HttpClient client, string suffixe)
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
        var evaluationId = await reponseEvaluation.Content.ReadFromJsonAsync<Guid>();

        var reponseStatutEleve = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"INSCRIT-{suffixe}", "Inscrit"));
        reponseStatutEleve.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatutEleve.Content.ReadFromJsonAsync<Guid>();

        var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi(
            $"MAT-{suffixe}", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutEleveId, null));
        reponseEleve.EnsureSuccessStatusCode();
        var eleveId = await reponseEleve.Content.ReadFromJsonAsync<Guid>();

        return (evaluationId, eleveId);
    }

    [Fact]
    public async Task Modifier_change_la_valeur_et_la_liste_refletele_la_nouvelle_note()
    {
        var client = await ObtenirClientAuthentifieAsync("note1");
        var (evaluationId, eleveId) = await CreerEvaluationEtEleveAsync(client, "note1");

        var reponseCreer = await client.PostAsJsonAsync("/api/notes", new CreerNoteRequeteApi(evaluationId, eleveId, 12, false));
        reponseCreer.EnsureSuccessStatusCode();
        var noteId = await reponseCreer.Content.ReadFromJsonAsync<Guid>();

        var reponseModifier = await client.PostAsJsonAsync($"/api/notes/{noteId}/modifier",
            new ModifierNoteRequeteApi(14, false, "Erreur de saisie"));
        Assert.Equal(HttpStatusCode.NoContent, reponseModifier.StatusCode);

        var reponseListe = await client.GetAsync("/api/notes");
        reponseListe.EnsureSuccessStatusCode();
        var notes = await reponseListe.Content.ReadFromJsonAsync<List<NoteDto>>();
        var note = Assert.Single(notes!);
        Assert.Equal(14, note.Valeur);
    }

    [Fact]
    public async Task Creer_une_deuxieme_note_pour_le_meme_couple_evaluation_eleve_retourne_409()
    {
        var client = await ObtenirClientAuthentifieAsync("note2");
        var (evaluationId, eleveId) = await CreerEvaluationEtEleveAsync(client, "note2");

        var premiere = await client.PostAsJsonAsync("/api/notes", new CreerNoteRequeteApi(evaluationId, eleveId, 12, false));
        Assert.Equal(HttpStatusCode.Created, premiere.StatusCode);

        var doublon = await client.PostAsJsonAsync("/api/notes", new CreerNoteRequeteApi(evaluationId, eleveId, 15, false));
        Assert.Equal(HttpStatusCode.Conflict, doublon.StatusCode);
    }

    [Fact]
    public async Task Creer_une_note_pour_une_evaluation_validee_retourne_400()
    {
        var client = await ObtenirClientAuthentifieAsync("note3");
        var (evaluationId, eleveId) = await CreerEvaluationEtEleveAsync(client, "note3");

        var reponseSoumettre = await client.PostAsync($"/api/evaluations/{evaluationId}/soumettre", content: null);
        reponseSoumettre.EnsureSuccessStatusCode();

        var reponseValider = await client.PostAsync($"/api/evaluations/{evaluationId}/valider", content: null);
        reponseValider.EnsureSuccessStatusCode();

        var reponseCreer = await client.PostAsJsonAsync("/api/notes", new CreerNoteRequeteApi(evaluationId, eleveId, 12, false));
        Assert.Equal(HttpStatusCode.BadRequest, reponseCreer.StatusCode);
    }
}
