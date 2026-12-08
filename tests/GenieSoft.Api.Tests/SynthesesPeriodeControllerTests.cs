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
public class SynthesesPeriodeControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public SynthesesPeriodeControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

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

    private async Task<(Guid ClasseId, Guid PeriodeId, Guid EleveId)> CreerClassePeriodeEtInscriptionAsync(HttpClient client, string suffixe)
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

        var reponsePeriode = await client.PostAsJsonAsync("/api/periodes-notation", new CreerPeriodeNotationRequeteApi(
            anneeScolaireId, $"Trimestre 1 {suffixe}", new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 12, 1, 0, 0, 0, DateTimeKind.Utc)));
        reponsePeriode.EnsureSuccessStatusCode();
        var periodeId = await reponsePeriode.Content.ReadFromJsonAsync<Guid>();

        var reponseInscription = await client.PostAsJsonAsync("/api/inscriptions", new CreerInscriptionRequeteApi(
            eleveId, anneeScolaireId, classeId, TypeInscription.Nouvelle));
        reponseInscription.EnsureSuccessStatusCode();

        return (classeId, periodeId, eleveId);
    }

    [Fact]
    public async Task Generer_puis_ObtenirListe_retourne_une_synthese_par_eleve_inscrit()
    {
        var client = await ObtenirClientAuthentifieAsync("synthese");
        var (classeId, periodeId, eleveId) = await CreerClassePeriodeEtInscriptionAsync(client, "synthese");

        var generation = await client.PostAsJsonAsync("/api/syntheses-periode/generer", new GenererSynthesesPeriodeRequeteApi(classeId, periodeId));
        Assert.Equal(HttpStatusCode.NoContent, generation.StatusCode);

        var liste = await client.GetFromJsonAsync<List<SyntheseDtoTest>>($"/api/syntheses-periode?classeId={classeId}&periodeId={periodeId}");
        Assert.Single(liste!, s => s.EleveId == eleveId);
    }

    /// <summary>
    /// Scénario complet exerçant le véritable algorithme de calcul (moyennes par matière, normalisation,
    /// pondération par coefficient, classement) plutôt que le cas vide (0 évaluation/note) déjà couvert
    /// ci-dessus. Construit une classe à 2 matières et 3 élèves :
    ///   - Matière A (coefficient explicite = 2 via CoefficientMatiere), évaluation notée sur 20.
    ///   - Matière B (coefficient explicite = 1 : un coefficient manquant est désormais refusé, §114 F5), évaluation notée sur 10
    ///     (note normalisée = valeur / 10 * 20 = valeur * 2).
    ///
    /// Vérification arithmétique à la main (arrondi Math.Round(x, 2, AwayFromZero)) :
    ///   - Élève 1 : NoteA = 12 (normalisée /20 = 12)      -> moyenne matière A = 12.00
    ///               NoteB = 6  (normalisée 6/10*20 = 12)  -> moyenne matière B = 12.00
    ///               MoyenneGenerale = (12*2 + 12*1) / 3 = 36 / 3 = 12.00
    ///   - Élève 2 : NoteA = 15                            -> moyenne matière A = 15.00
    ///               NoteB = 3  (normalisée 3/10*20 = 6)   -> moyenne matière B = 6.00
    ///               MoyenneGenerale = (15*2 + 6*1) / 3 = 36 / 3 = 12.00  => ÉGALITÉ GENUINE avec Élève 1
    ///               (profils par matière différents, moyenne pondérée strictement identique)
    ///   - Élève 3 : NoteA = 8                             -> moyenne matière A = 8.00
    ///               NoteB = Absent = true (compte comme 0, jamais exclue) -> moyenne matière B = 0.00
    ///               MoyenneGenerale = (8*2 + 0*1) / 3 = 16 / 3 = 5.333... -> 5.33 (nettement différent, dernier)
    ///
    /// Classement : Élève 1 et Élève 2 sont EX AEQUO, tous deux 1er ; Élève 3 est 3e, le rang 2 étant sauté (RAPPORT.md §114, F2 —
    /// avant, l'égalité était départagée par l'identifiant, donc au hasard). EffectifClasse = 3 pour les trois lignes.
    /// </summary>
    [Fact]
    public async Task Generer_calcule_moyennes_ponderees_egalite_et_est_idempotent()
    {
        var client = await ObtenirClientAuthentifieAsync("algo");
        var scenario = await CreerScenarioAlgorithmeCompletAsync(client, "algo");

        var premiereGeneration = await client.PostAsJsonAsync(
            "/api/syntheses-periode/generer", new GenererSynthesesPeriodeRequeteApi(scenario.ClasseId, scenario.PeriodeId));
        Assert.Equal(HttpStatusCode.NoContent, premiereGeneration.StatusCode);

        var liste = await client.GetFromJsonAsync<List<SyntheseCompleteDtoTest>>(
            $"/api/syntheses-periode?classeId={scenario.ClasseId}&periodeId={scenario.PeriodeId}");
        Assert.Equal(3, liste!.Count);

        var syntheseEleve1 = liste.Single(s => s.EleveId == scenario.Eleve1Id);
        var syntheseEleve2 = liste.Single(s => s.EleveId == scenario.Eleve2Id);
        var syntheseEleve3 = liste.Single(s => s.EleveId == scenario.Eleve3Id);

        // Moyennes par matière normalisées et arrondies à 2 décimales.
        Assert.Equal(12.00m, syntheseEleve1.MoyennesMatieres[scenario.MatiereAId]);
        Assert.Equal(12.00m, syntheseEleve1.MoyennesMatieres[scenario.MatiereBId]);
        Assert.Equal(15.00m, syntheseEleve2.MoyennesMatieres[scenario.MatiereAId]);
        Assert.Equal(6.00m, syntheseEleve2.MoyennesMatieres[scenario.MatiereBId]);
        Assert.Equal(8.00m, syntheseEleve3.MoyennesMatieres[scenario.MatiereAId]);
        Assert.Equal(0.00m, syntheseEleve3.MoyennesMatieres[scenario.MatiereBId]);

        // Moyenne générale pondérée (coefficient matière A = 2, matière B = 1).
        Assert.Equal(12.00m, syntheseEleve1.MoyenneGenerale);
        Assert.Equal(12.00m, syntheseEleve2.MoyenneGenerale);
        Assert.Equal(5.33m, syntheseEleve3.MoyenneGenerale);

        // Égalité génuine entre Élève 1 et Élève 2 : même rang, le suivant est sauté (1, 1, 3).
        Assert.Equal(1, syntheseEleve1.Rang);
        Assert.Equal(1, syntheseEleve2.Rang);
        Assert.Equal(3, syntheseEleve3.Rang);

        Assert.Equal(3, syntheseEleve1.EffectifClasse);
        Assert.Equal(3, syntheseEleve2.EffectifClasse);
        Assert.Equal(3, syntheseEleve3.EffectifClasse);

        // Régénération idempotente : un second appel remplace les lignes existantes, ne les accumule pas.
        var secondeGeneration = await client.PostAsJsonAsync(
            "/api/syntheses-periode/generer", new GenererSynthesesPeriodeRequeteApi(scenario.ClasseId, scenario.PeriodeId));
        Assert.Equal(HttpStatusCode.NoContent, secondeGeneration.StatusCode);

        var listeApresRegeneration = await client.GetFromJsonAsync<List<SyntheseCompleteDtoTest>>(
            $"/api/syntheses-periode?classeId={scenario.ClasseId}&periodeId={scenario.PeriodeId}");
        Assert.Equal(3, listeApresRegeneration!.Count);
    }

    private sealed record ScenarioAlgorithmeComplet(
        Guid ClasseId, Guid PeriodeId, Guid MatiereAId, Guid MatiereBId, Guid Eleve1Id, Guid Eleve2Id, Guid Eleve3Id);

    private async Task<ScenarioAlgorithmeComplet> CreerScenarioAlgorithmeCompletAsync(HttpClient client, string suffixe)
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

        // Deux matières : A avec coefficient explicite (2), B sans coefficient (défaut = 1).
        var reponseMatiereA = await client.PostAsJsonAsync("/api/matieres", new CreerMatiereRequeteApi($"Mathématiques {suffixe}", null));
        reponseMatiereA.EnsureSuccessStatusCode();
        var matiereAId = await reponseMatiereA.Content.ReadFromJsonAsync<Guid>();

        var reponseMatiereB = await client.PostAsJsonAsync("/api/matieres", new CreerMatiereRequeteApi($"Français {suffixe}", null));
        reponseMatiereB.EnsureSuccessStatusCode();
        var matiereBId = await reponseMatiereB.Content.ReadFromJsonAsync<Guid>();

        var reponseCoefficient = await client.PostAsJsonAsync("/api/coefficients-matiere", new CreerCoefficientMatiereRequeteApi(
            matiereAId, niveauClasseId, anneeScolaireId, 2m));
        reponseCoefficient.EnsureSuccessStatusCode();

        // RAPPORT.md §114, F5 : un coefficient manquant n'est plus remplacé par 1 en silence, il est refusé. Il est donc posé explicitement.
        (await client.PostAsJsonAsync("/api/coefficients-matiere", new CreerCoefficientMatiereRequeteApi(
            matiereBId, niveauClasseId, anneeScolaireId, 1m))).EnsureSuccessStatusCode();

        var reponseStatutEnseignant = await client.PostAsJsonAsync("/api/statuts-enseignants", new CreerStatutEnseignantRequeteApi($"TITU-{suffixe}", "Titulaire"));
        reponseStatutEnseignant.EnsureSuccessStatusCode();
        var statutEnseignantId = await reponseStatutEnseignant.Content.ReadFromJsonAsync<Guid>();

        var reponseEnseignant = await client.PostAsJsonAsync("/api/enseignants", new CreerEnseignantRequeteApi("Amadou", "Ibrahim", statutEnseignantId, null, null, null, null, null, MatiereIds: [matiereAId, matiereBId]));
        reponseEnseignant.EnsureSuccessStatusCode();
        var enseignantId = await reponseEnseignant.Content.ReadFromJsonAsync<Guid>();
        (await client.PostAsJsonAsync("/api/affectations-enseignants", new CreerAffectationEnseignantRequeteApi(enseignantId, classeId, matiereAId, anneeScolaireId, null, null, false))).EnsureSuccessStatusCode(); // Travail 23 : évaluation et créneau exigent l'affectation
        (await client.PostAsJsonAsync("/api/affectations-enseignants", new CreerAffectationEnseignantRequeteApi(enseignantId, classeId, matiereBId, anneeScolaireId, null, null, false))).EnsureSuccessStatusCode(); // Travail 23 : évaluation et créneau exigent l'affectation

        var reponseTypeEvaluation = await client.PostAsJsonAsync("/api/types-evaluation", new CreerTypeEvaluationRequeteApi($"DEVOIR-{suffixe}", "Devoir"));
        reponseTypeEvaluation.EnsureSuccessStatusCode();
        var typeEvaluationId = await reponseTypeEvaluation.Content.ReadFromJsonAsync<Guid>();

        // Évaluation matière A notée sur 20 (normalisation identité).
        var reponseEvalA = await client.PostAsJsonAsync("/api/evaluations", new CreerEvaluationRequeteApi(
            periodeId, classeId, matiereAId, enseignantId, typeEvaluationId, $"Devoir A {suffixe}",
            new DateTime(2025, 10, 1, 0, 0, 0, DateTimeKind.Utc), 20, 1));
        reponseEvalA.EnsureSuccessStatusCode();
        var evalAId = await reponseEvalA.Content.ReadFromJsonAsync<Guid>();

        // Évaluation matière B notée sur 10 (normalisation x2) -> exerce la normalisation sur 20.
        var reponseEvalB = await client.PostAsJsonAsync("/api/evaluations", new CreerEvaluationRequeteApi(
            periodeId, classeId, matiereBId, enseignantId, typeEvaluationId, $"Devoir B {suffixe}",
            new DateTime(2025, 10, 2, 0, 0, 0, DateTimeKind.Utc), 10, 1));
        reponseEvalB.EnsureSuccessStatusCode();
        var evalBId = await reponseEvalB.Content.ReadFromJsonAsync<Guid>();

        var reponseStatutEleve = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"INSCRIT-{suffixe}", "Inscrit"));
        reponseStatutEleve.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatutEleve.Content.ReadFromJsonAsync<Guid>();

        async Task<Guid> CreerEleveEtInscriptionAsync(string matricule, string prenom)
        {
            var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi(
                matricule, prenom, "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutEleveId, null));
            reponseEleve.EnsureSuccessStatusCode();
            var eleveId = await reponseEleve.Content.ReadFromJsonAsync<Guid>();

            var reponseInscription = await client.PostAsJsonAsync("/api/inscriptions", new CreerInscriptionRequeteApi(
                eleveId, anneeScolaireId, classeId, TypeInscription.Nouvelle));
            reponseInscription.EnsureSuccessStatusCode();

            return eleveId;
        }

        var eleve1Id = await CreerEleveEtInscriptionAsync($"MAT-1-{suffixe}", "Fatima");
        var eleve2Id = await CreerEleveEtInscriptionAsync($"MAT-2-{suffixe}", "Aïcha");
        var eleve3Id = await CreerEleveEtInscriptionAsync($"MAT-3-{suffixe}", "Halima");

        // Notes matière A (notée sur 20 -> normalisation identité).
        (await client.PostAsJsonAsync("/api/notes", new CreerNoteRequeteApi(evalAId, eleve1Id, 12m, false))).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync("/api/notes", new CreerNoteRequeteApi(evalAId, eleve2Id, 15m, false))).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync("/api/notes", new CreerNoteRequeteApi(evalAId, eleve3Id, 8m, false))).EnsureSuccessStatusCode();

        // Notes matière B (notée sur 10 -> normalisation x2) ; élève 3 absent (compte comme 0, pas exclu).
        (await client.PostAsJsonAsync("/api/notes", new CreerNoteRequeteApi(evalBId, eleve1Id, 6m, false))).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync("/api/notes", new CreerNoteRequeteApi(evalBId, eleve2Id, 3m, false))).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync("/api/notes", new CreerNoteRequeteApi(evalBId, eleve3Id, null, true))).EnsureSuccessStatusCode();

        // Valider les deux évaluations (Validee gèle les notes ; seules les évaluations Validee entrent dans le calcul).
        foreach (var evaluationId in new[] { evalAId, evalBId })
        {
            (await client.PostAsync($"/api/evaluations/{evaluationId}/soumettre", content: null)).EnsureSuccessStatusCode();
            (await client.PostAsync($"/api/evaluations/{evaluationId}/valider", content: null)).EnsureSuccessStatusCode();
        }

        return new ScenarioAlgorithmeComplet(classeId, periodeId, matiereAId, matiereBId, eleve1Id, eleve2Id, eleve3Id);
    }

    private sealed record SyntheseDtoTest(Guid Id, Guid EleveId, decimal? MoyenneGenerale, int? Rang);

    private sealed record SyntheseCompleteDtoTest(
        Guid Id, Guid EleveId, Guid PeriodeId, Guid ClasseId, Dictionary<Guid, decimal> MoyennesMatieres,
        decimal? MoyenneGenerale, int? Rang, int? EffectifClasse);
}
