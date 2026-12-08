using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.CreneauxEdt.Queries.ObtenirCreneaux;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Api.Tests;

[Collection("Api")]
public class CreneauxEdtControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public CreneauxEdtControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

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

    private async Task<(Guid classeId, Guid matiereId, Guid enseignantId, Guid anneeScolaireId)> CreerPrerequisAsync(HttpClient client, string suffixe)
    {
        var reponseNiveau = await client.PostAsJsonAsync("/api/niveaux-classes", new CreerNiveauClasseRequeteApi("6ème", Cycle.College));
        reponseNiveau.EnsureSuccessStatusCode();
        var niveauClasseId = await reponseNiveau.Content.ReadFromJsonAsync<Guid>();

        var reponseAnnee = await client.PostAsJsonAsync("/api/annees-scolaires", new CreerAnneeScolaireRequeteApi(
            "2026-2027", new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc)));
        reponseAnnee.EnsureSuccessStatusCode();
        var anneeScolaireId = await reponseAnnee.Content.ReadFromJsonAsync<Guid>();

        var reponseClasse = await client.PostAsJsonAsync("/api/classes", new CreerClasseRequeteApi(
            $"6ème A {suffixe}", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General, null, null, null));
        reponseClasse.EnsureSuccessStatusCode();
        var classeId = await reponseClasse.Content.ReadFromJsonAsync<Guid>();

        var reponseMatiere = await client.PostAsJsonAsync("/api/matieres", new CreerMatiereRequeteApi($"Mathématiques {suffixe}", null));
        reponseMatiere.EnsureSuccessStatusCode();
        var matiereId = await reponseMatiere.Content.ReadFromJsonAsync<Guid>();

        var reponseStatut = await client.PostAsJsonAsync("/api/statuts-enseignants", new CreerStatutEnseignantRequeteApi($"TIT-{suffixe}", "Titulaire"));
        reponseStatut.EnsureSuccessStatusCode();
        var statutEnseignantId = await reponseStatut.Content.ReadFromJsonAsync<Guid>();

        var reponseEnseignant = await client.PostAsJsonAsync("/api/enseignants", new CreerEnseignantRequeteApi(
            "Amadou", "Ibrahim", statutEnseignantId, null, null, null, null, null, MatiereIds: [matiereId]));
        reponseEnseignant.EnsureSuccessStatusCode();
        var enseignantId = await reponseEnseignant.Content.ReadFromJsonAsync<Guid>();
        (await client.PostAsJsonAsync("/api/affectations-enseignants", new CreerAffectationEnseignantRequeteApi(enseignantId, classeId, matiereId, anneeScolaireId, null, null, false))).EnsureSuccessStatusCode(); // Travail 23 : un créneau exige l'affectation

        return (classeId, matiereId, enseignantId, anneeScolaireId);
    }

    [Fact]
    public async Task Creer_puis_ObtenirListe_retourne_le_creneau_cree()
    {
        var client = await ObtenirClientAuthentifieAsync("edt-creer");
        var (classeId, matiereId, enseignantId, anneeScolaireId) = await CreerPrerequisAsync(client, "edt-creer");

        var reponseCreer = await client.PostAsJsonAsync("/api/creneaux-edt", new CreerCreneauRequeteApi(
            classeId, matiereId, enseignantId, anneeScolaireId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), "Salle 12"));
        Assert.Equal(HttpStatusCode.Created, reponseCreer.StatusCode);
        var creneauId = await reponseCreer.Content.ReadFromJsonAsync<Guid>();

        var creneaux = await client.GetFromJsonAsync<List<CreneauEdtDto>>("/api/creneaux-edt");
        var creneau = Assert.Single(creneaux!, c => c.Id == creneauId);
        Assert.Equal("Salle 12", creneau.Salle);
    }

    [Fact]
    public async Task Creer_refuse_avec_400_un_creneau_qui_chevauche_le_meme_enseignant()
    {
        var client = await ObtenirClientAuthentifieAsync("edt-conflit");
        var (classeId, matiereId, enseignantId, anneeScolaireId) = await CreerPrerequisAsync(client, "edt-conflit");
        (await client.PostAsJsonAsync("/api/creneaux-edt", new CreerCreneauRequeteApi(
            classeId, matiereId, enseignantId, anneeScolaireId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null))).EnsureSuccessStatusCode();

        var reponseConflit = await client.PostAsJsonAsync("/api/creneaux-edt", new CreerCreneauRequeteApi(
            classeId, matiereId, enseignantId, anneeScolaireId, 1, new TimeSpan(8, 30, 0), new TimeSpan(9, 30, 0), null));

        Assert.Equal(HttpStatusCode.BadRequest, reponseConflit.StatusCode);
    }

    [Fact]
    public async Task Modifier_persiste_les_nouvelles_valeurs()
    {
        var client = await ObtenirClientAuthentifieAsync("edt-modifier");
        var (classeId, matiereId, enseignantId, anneeScolaireId) = await CreerPrerequisAsync(client, "edt-modifier");
        var reponseCreer = await client.PostAsJsonAsync("/api/creneaux-edt", new CreerCreneauRequeteApi(
            classeId, matiereId, enseignantId, anneeScolaireId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), "Salle 1"));
        var creneauId = await reponseCreer.Content.ReadFromJsonAsync<Guid>();

        var reponseModifier = await client.PutAsJsonAsync($"/api/creneaux-edt/{creneauId}", new ModifierCreneauRequeteApi(
            matiereId, enseignantId, 3, TimeSpan.FromHours(14), TimeSpan.FromHours(15), "Salle 9"));
        Assert.Equal(HttpStatusCode.NoContent, reponseModifier.StatusCode);

        var creneaux = await client.GetFromJsonAsync<List<CreneauEdtDto>>("/api/creneaux-edt");
        var creneau = Assert.Single(creneaux!, c => c.Id == creneauId);
        Assert.Equal(3, creneau.JourSemaine);
        Assert.Equal(TimeSpan.FromHours(14), creneau.HeureDebut);
        Assert.Equal("Salle 9", creneau.Salle);
    }

    [Fact]
    public async Task Creer_refuse_avec_404_une_classe_dun_autre_etablissement()
    {
        var clientProprietaire = await ObtenirClientAuthentifieAsync("edt-proprietaire");
        var (classeProprietaireId, _, _, _) = await CreerPrerequisAsync(clientProprietaire, "edt-proprietaire");

        var clientAutre = await ObtenirClientAuthentifieAsync("edt-autre");
        var (_, matiereAutreId, enseignantAutreId, anneeScolaireAutreId) = await CreerPrerequisAsync(clientAutre, "edt-autre");

        var reponse = await clientAutre.PostAsJsonAsync("/api/creneaux-edt", new CreerCreneauRequeteApi(
            classeProprietaireId, matiereAutreId, enseignantAutreId, anneeScolaireAutreId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null));

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
    }
}
