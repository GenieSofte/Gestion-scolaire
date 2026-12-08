using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Bulletins.Queries.ObtenirBulletins;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Api.Tests;

[Collection("Api")]
public class BulletinsControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public BulletinsControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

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

    private sealed record Scenario(Guid ClasseId, Guid PeriodeId, Guid EleveId, Guid MatiereId);

    private async Task<Scenario> CreerScenarioAvecUneMatiereNoteeAsync(HttpClient client, string suffixe)
    {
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

        var reponsePeriode = await client.PostAsJsonAsync("/api/periodes-notation", new CreerPeriodeNotationRequeteApi(
            anneeScolaireId, $"Trimestre 1 {suffixe}", new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 12, 1, 0, 0, 0, DateTimeKind.Utc)));
        reponsePeriode.EnsureSuccessStatusCode();
        var periodeId = await reponsePeriode.Content.ReadFromJsonAsync<Guid>();

        var reponseMatiere = await client.PostAsJsonAsync("/api/matieres", new CreerMatiereRequeteApi($"Mathématiques {suffixe}", null));
        reponseMatiere.EnsureSuccessStatusCode();
        var matiereId = await reponseMatiere.Content.ReadFromJsonAsync<Guid>();

        // Le coefficient d'une ligne de bulletin provient de CoefficientMatiere (clé NiveauClasse+AnnéeScolaire+Matière),
        // pas du Coefficient d'AffectationEnseignant (qui ne sert qu'à la charge d'enseignement) : voir GenererBulletinsHandler.
        (await client.PostAsJsonAsync("/api/coefficients-matiere", new CreerCoefficientMatiereRequeteApi(
            matiereId, niveauClasseId, anneeScolaireId, 2m))).EnsureSuccessStatusCode();

        var reponseStatutEnseignant = await client.PostAsJsonAsync("/api/statuts-enseignants", new CreerStatutEnseignantRequeteApi($"TITU-{suffixe}", "Titulaire"));
        reponseStatutEnseignant.EnsureSuccessStatusCode();
        var statutEnseignantId = await reponseStatutEnseignant.Content.ReadFromJsonAsync<Guid>();

        var reponseEnseignant = await client.PostAsJsonAsync("/api/enseignants", new CreerEnseignantRequeteApi("Amadou", "Ibrahim", statutEnseignantId, null, null, null, null, null, MatiereIds: [matiereId]));
        reponseEnseignant.EnsureSuccessStatusCode();
        var enseignantId = await reponseEnseignant.Content.ReadFromJsonAsync<Guid>();

        (await client.PostAsJsonAsync("/api/affectations-enseignants", new CreerAffectationEnseignantRequeteApi(
            enseignantId, classeId, matiereId, anneeScolaireId, 2m, null, true))).EnsureSuccessStatusCode();

        var reponseTypeEvaluation = await client.PostAsJsonAsync("/api/types-evaluation", new CreerTypeEvaluationRequeteApi($"DEVOIR-{suffixe}", "Devoir"));
        reponseTypeEvaluation.EnsureSuccessStatusCode();
        var typeEvaluationId = await reponseTypeEvaluation.Content.ReadFromJsonAsync<Guid>();

        var reponseEval = await client.PostAsJsonAsync("/api/evaluations", new CreerEvaluationRequeteApi(
            periodeId, classeId, matiereId, enseignantId, typeEvaluationId, $"Devoir {suffixe}",
            new DateTime(2025, 10, 1, 0, 0, 0, DateTimeKind.Utc), 20, 1));
        reponseEval.EnsureSuccessStatusCode();
        var evalId = await reponseEval.Content.ReadFromJsonAsync<Guid>();

        var reponseStatutEleve = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"INSCRIT-{suffixe}", "Inscrit"));
        reponseStatutEleve.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatutEleve.Content.ReadFromJsonAsync<Guid>();

        var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi(
            $"MAT-{suffixe}", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutEleveId, null));
        reponseEleve.EnsureSuccessStatusCode();
        var eleveId = await reponseEleve.Content.ReadFromJsonAsync<Guid>();

        (await client.PostAsJsonAsync("/api/inscriptions", new CreerInscriptionRequeteApi(eleveId, anneeScolaireId, classeId, TypeInscription.Nouvelle))).EnsureSuccessStatusCode();

        (await client.PostAsJsonAsync("/api/notes", new CreerNoteRequeteApi(evalId, eleveId, 15m, false))).EnsureSuccessStatusCode();

        (await client.PostAsync($"/api/evaluations/{evalId}/soumettre", content: null)).EnsureSuccessStatusCode();
        (await client.PostAsync($"/api/evaluations/{evalId}/valider", content: null)).EnsureSuccessStatusCode();

        (await client.PostAsJsonAsync("/api/syntheses-periode/generer", new GenererSynthesesPeriodeRequeteApi(classeId, periodeId))).EnsureSuccessStatusCode();

        return new Scenario(classeId, periodeId, eleveId, matiereId);
    }

    [Fact]
    public async Task Generer_cree_un_bulletin_avec_une_ligne_par_matiere_et_une_synthese()
    {
        var client = await ObtenirClientAuthentifieAsync("bulletin-generer");
        var scenario = await CreerScenarioAvecUneMatiereNoteeAsync(client, "bulletin-generer");

        var generation = await client.PostAsJsonAsync("/api/bulletins/generer", new GenererBulletinsRequeteApi(scenario.ClasseId, scenario.PeriodeId));
        Assert.Equal(HttpStatusCode.NoContent, generation.StatusCode);

        var liste = await client.GetFromJsonAsync<List<BulletinDto>>($"/api/bulletins?classeId={scenario.ClasseId}&periodeId={scenario.PeriodeId}");
        var bulletin = liste!.Single(b => b.EleveId == scenario.EleveId);

        Assert.Equal(1, bulletin.Version);
        // Générer ne publie jamais (RAPPORT.md §114, F8), même avec le gabarit système sans validation préalable.
        Assert.Equal(StatutBulletin.Genere, bulletin.Statut);
        var ligne = bulletin.Lignes.Single(l => l.MatiereId == scenario.MatiereId);
        Assert.Equal("Amadou Ibrahim", ligne.NomEnseignant);
        Assert.Equal(2m, ligne.Coefficient);
        Assert.Equal(15m, ligne.MoyenneEleve);
        Assert.NotNull(bulletin.Synthese);
        Assert.Equal(15m, bulletin.Synthese!.MoyenneGenerale);
    }

    [Fact]
    public async Task Generer_refuse_400_si_aucune_synthese_de_periode_nexiste()
    {
        var client = await ObtenirClientAuthentifieAsync("bulletin-sans-synthese");
        var reponseNiveau = await client.PostAsJsonAsync("/api/niveaux-classes", new CreerNiveauClasseRequeteApi("6e-sans-synthese", Cycle.College));
        var niveauClasseId = await reponseNiveau.Content.ReadFromJsonAsync<Guid>();
        var reponseAnnee = await client.PostAsJsonAsync("/api/annees-scolaires", new CreerAnneeScolaireRequeteApi(
            "2025-2026-sans-synthese", new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc)));
        var anneeScolaireId = await reponseAnnee.Content.ReadFromJsonAsync<Guid>();
        var reponseClasse = await client.PostAsJsonAsync("/api/classes", new CreerClasseRequeteApi(
            "6e Z", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General, null, null, null));
        var classeId = await reponseClasse.Content.ReadFromJsonAsync<Guid>();
        var reponsePeriode = await client.PostAsJsonAsync("/api/periodes-notation", new CreerPeriodeNotationRequeteApi(
            anneeScolaireId, "Trimestre 1 sans synthese", new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 12, 1, 0, 0, 0, DateTimeKind.Utc)));
        var periodeId = await reponsePeriode.Content.ReadFromJsonAsync<Guid>();

        var generation = await client.PostAsJsonAsync("/api/bulletins/generer", new GenererBulletinsRequeteApi(classeId, periodeId));

        Assert.Equal(HttpStatusCode.BadRequest, generation.StatusCode);
    }

    [Fact]
    public async Task Avec_le_gabarit_systeme_la_publication_reste_explicite_et_une_seconde_est_refusee()
    {
        var client = await ObtenirClientAuthentifieAsync("bulletin-publier-refus");
        var scenario = await CreerScenarioAvecUneMatiereNoteeAsync(client, "bulletin-publier-refus");
        (await client.PostAsJsonAsync("/api/bulletins/generer", new GenererBulletinsRequeteApi(scenario.ClasseId, scenario.PeriodeId))).EnsureSuccessStatusCode();

        var liste = await client.GetFromJsonAsync<List<BulletinDto>>($"/api/bulletins?eleveId={scenario.EleveId}");
        var bulletinId = liste!.Single().Id;

        // Avant le §114 (F8), le gabarit système publiait dès la génération et cette première publication était refusée : elle est désormais le seul moyen de publier.
        var publication = await client.PostAsJsonAsync($"/api/bulletins/{bulletinId}/publier", new PublierBulletinRequeteApi("Commentaire", "Décision"));
        Assert.Equal(HttpStatusCode.NoContent, publication.StatusCode);

        var secondePublication = await client.PostAsJsonAsync($"/api/bulletins/{bulletinId}/publier", new PublierBulletinRequeteApi("Autre", "Autre"));
        Assert.Equal(HttpStatusCode.BadRequest, secondePublication.StatusCode);
    }

    [Fact]
    public async Task Generer_refuse_400_une_matiere_notee_sans_coefficient_pour_le_niveau()
    {
        // RAPPORT.md §114, F5 : plus de coefficient 1 en silence. Le refus a lieu dès le calcul des synthèses, qui précède la génération.
        var client = await ObtenirClientAuthentifieAsync("bulletin-sans-coefficient");
        var reponseNiveau = await client.PostAsJsonAsync("/api/niveaux-classes", new CreerNiveauClasseRequeteApi("6e-sans-coef", Cycle.College));
        var niveauClasseId = await reponseNiveau.Content.ReadFromJsonAsync<Guid>();
        var reponseAnnee = await client.PostAsJsonAsync("/api/annees-scolaires", new CreerAnneeScolaireRequeteApi(
            "2025-2026-sans-coef", new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc)));
        var anneeScolaireId = await reponseAnnee.Content.ReadFromJsonAsync<Guid>();
        var reponseClasse = await client.PostAsJsonAsync("/api/classes", new CreerClasseRequeteApi(
            "6e Y", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General, null, null, null));
        var classeId = await reponseClasse.Content.ReadFromJsonAsync<Guid>();
        var reponsePeriode = await client.PostAsJsonAsync("/api/periodes-notation", new CreerPeriodeNotationRequeteApi(
            anneeScolaireId, "Trimestre 1 sans coef", new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 12, 1, 0, 0, 0, DateTimeKind.Utc)));
        var periodeId = await reponsePeriode.Content.ReadFromJsonAsync<Guid>();
        var matiereId = await (await client.PostAsJsonAsync("/api/matieres", new CreerMatiereRequeteApi("Physique sans coef", null))).Content.ReadFromJsonAsync<Guid>();
        var statutEnseignantId = await (await client.PostAsJsonAsync("/api/statuts-enseignants", new CreerStatutEnseignantRequeteApi("TITU-sans-coef", "Titulaire"))).Content.ReadFromJsonAsync<Guid>();
        var enseignantId = await (await client.PostAsJsonAsync("/api/enseignants", new CreerEnseignantRequeteApi("Moussa", "Garba", statutEnseignantId, null, null, null, null, null, MatiereIds: [matiereId]))).Content.ReadFromJsonAsync<Guid>();
        (await client.PostAsJsonAsync("/api/affectations-enseignants", new CreerAffectationEnseignantRequeteApi(enseignantId, classeId, matiereId, anneeScolaireId, null, null, false))).EnsureSuccessStatusCode(); // Travail 23 : évaluation et créneau exigent l'affectation
        var typeId = await (await client.PostAsJsonAsync("/api/types-evaluation", new CreerTypeEvaluationRequeteApi("DEVOIR-sans-coef", "Devoir"))).Content.ReadFromJsonAsync<Guid>();
        var evalId = await (await client.PostAsJsonAsync("/api/evaluations", new CreerEvaluationRequeteApi(
            periodeId, classeId, matiereId, enseignantId, typeId, "Devoir sans coef", new DateTime(2025, 10, 1, 0, 0, 0, DateTimeKind.Utc), 20, 1))).Content.ReadFromJsonAsync<Guid>();
        var statutEleveId = await (await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi("INSCRIT-sans-coef", "Inscrit"))).Content.ReadFromJsonAsync<Guid>();
        var eleveId = await (await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi(
            "MAT-sans-coef", "Awa", "Issa", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutEleveId, null))).Content.ReadFromJsonAsync<Guid>();
        (await client.PostAsJsonAsync("/api/inscriptions", new CreerInscriptionRequeteApi(eleveId, anneeScolaireId, classeId, TypeInscription.Nouvelle))).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync("/api/notes", new CreerNoteRequeteApi(evalId, eleveId, 12m, false))).EnsureSuccessStatusCode();
        (await client.PostAsync($"/api/evaluations/{evalId}/soumettre", content: null)).EnsureSuccessStatusCode();
        (await client.PostAsync($"/api/evaluations/{evalId}/valider", content: null)).EnsureSuccessStatusCode();

        var synthese = await client.PostAsJsonAsync("/api/syntheses-periode/generer", new GenererSynthesesPeriodeRequeteApi(classeId, periodeId));

        Assert.Equal(HttpStatusCode.BadRequest, synthese.StatusCode);
        Assert.Contains("Physique sans coef", await synthese.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Publier_change_le_statut_et_enregistre_la_decision()
    {
        var client = await ObtenirClientAuthentifieAsync("bulletin-publier");

        // Un gabarit propre à l'établissement avec ValidationAvantPublication=true fait naître les bulletins
        // à l'état Genere (au lieu de Publie immédiatement via le gabarit système), rendant la publication explicite atteignable.
        (await client.PostAsJsonAsync("/api/gabarits-bulletin", new CreerGabaritBulletinRequeteApi(
            "Gabarit établissement", null, null, null, ParDefaut: true, ValidationAvantPublication: true))).EnsureSuccessStatusCode();

        var scenario = await CreerScenarioAvecUneMatiereNoteeAsync(client, "bulletin-publier");
        (await client.PostAsJsonAsync("/api/bulletins/generer", new GenererBulletinsRequeteApi(scenario.ClasseId, scenario.PeriodeId))).EnsureSuccessStatusCode();

        var listeInitiale = await client.GetFromJsonAsync<List<BulletinDto>>($"/api/bulletins?eleveId={scenario.EleveId}");
        var bulletinAvant = listeInitiale!.Single();
        Assert.Equal(StatutBulletin.Genere, bulletinAvant.Statut);

        var publication = await client.PostAsJsonAsync($"/api/bulletins/{bulletinAvant.Id}/publier", new PublierBulletinRequeteApi("Commentaire", "Décision"));
        Assert.Equal(HttpStatusCode.NoContent, publication.StatusCode);

        var listeApres = await client.GetFromJsonAsync<List<BulletinDto>>($"/api/bulletins?eleveId={scenario.EleveId}");
        var bulletinApres = listeApres!.Single(b => b.Id == bulletinAvant.Id);
        Assert.Equal(StatutBulletin.Publie, bulletinApres.Statut);
        Assert.NotNull(bulletinApres.Synthese);
        Assert.Equal("Commentaire", bulletinApres.Synthese!.CommentaireDirection);
        Assert.Equal("Décision", bulletinApres.Synthese!.Decision);

        var secondePublication = await client.PostAsJsonAsync($"/api/bulletins/{bulletinAvant.Id}/publier", new PublierBulletinRequeteApi("Autre", "Autre"));
        Assert.Equal(HttpStatusCode.BadRequest, secondePublication.StatusCode);
    }
}
