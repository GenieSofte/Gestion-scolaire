using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Eleves.Queries.ObtenirEleves;
using GenieSoft.Application.Eleves.Queries.ObtenirHistoriqueStatutEleve;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Api.Tests;

[Collection("Api")]
public class ElevesControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public ElevesControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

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

    [Fact]
    public async Task Creer_un_eleve_avec_un_matricule_deja_utilise_retourne_409()
    {
        var client = await ObtenirClientAuthentifieAsync("eleve1");

        var reponseStatutEleve = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi("INSCRIT-eleve1", "Inscrit"));
        reponseStatutEleve.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatutEleve.Content.ReadFromJsonAsync<Guid>();

        var premiere = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi(
            "MAT-DOUBLON", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutEleveId, null));
        Assert.Equal(HttpStatusCode.Created, premiere.StatusCode);

        var doublon = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi(
            "MAT-DOUBLON", "Aïchatou", "Moussa", new DateTime(2013, 5, 20, 0, 0, 0, DateTimeKind.Utc), statutEleveId, null));
        Assert.Equal(HttpStatusCode.Conflict, doublon.StatusCode);
    }

    [Fact]
    public async Task ChangerStatut_puis_ObtenirHistoriqueStatut_retourne_lentree_avec_les_bons_codes()
    {
        var client = await ObtenirClientAuthentifieAsync("statut1");

        var reponseStatutInitial = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi("INSCRIT-statut1", "Inscrit"));
        reponseStatutInitial.EnsureSuccessStatusCode();
        var statutInitialId = await reponseStatutInitial.Content.ReadFromJsonAsync<Guid>();

        var reponseNouveauStatut = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi("SUSPENDU-statut1", "Suspendu"));
        reponseNouveauStatut.EnsureSuccessStatusCode();
        var nouveauStatutId = await reponseNouveauStatut.Content.ReadFromJsonAsync<Guid>();

        var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi(
            "MAT-statut1", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutInitialId, null));
        reponseEleve.EnsureSuccessStatusCode();
        var eleveId = await reponseEleve.Content.ReadFromJsonAsync<Guid>();

        var reponseChanger = await client.PostAsJsonAsync($"/api/eleves/{eleveId}/changer-statut", new ChangerStatutEleveRequeteApi(nouveauStatutId));
        Assert.Equal(HttpStatusCode.NoContent, reponseChanger.StatusCode);

        var reponseListeApresChangement = await client.GetAsync("/api/eleves");
        reponseListeApresChangement.EnsureSuccessStatusCode();
        var elevesApresChangement = await reponseListeApresChangement.Content.ReadFromJsonAsync<List<EleveDto>>();
        var eleveModifie = Assert.Single(elevesApresChangement!, e => e.Id == eleveId);
        Assert.Equal(nouveauStatutId, eleveModifie.StatutEleveId);

        var reponseHistorique = await client.GetAsync($"/api/eleves/{eleveId}/historique-statut");
        reponseHistorique.EnsureSuccessStatusCode();
        var historique = await reponseHistorique.Content.ReadFromJsonAsync<List<HistoriqueStatutEleveDto>>();

        var entree = Assert.Single(historique!);
        Assert.Equal("INSCRIT-statut1", entree.AncienStatut);
        Assert.Equal("SUSPENDU-statut1", entree.NouveauStatut);
    }

    [Fact]
    public async Task Modifier_un_eleve_change_reellement_son_identite_sans_toucher_au_matricule_ni_au_statut()
    {
        var client = await ObtenirClientAuthentifieAsync("modif1");

        var reponseStatut = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi("INSCRIT-modif1", "Inscrit"));
        reponseStatut.EnsureSuccessStatusCode();
        var statutId = await reponseStatut.Content.ReadFromJsonAsync<Guid>();

        var reponseCreation = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi(
            "MAT-modif1", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutId, "Féminin"));
        reponseCreation.EnsureSuccessStatusCode();
        var eleveId = await reponseCreation.Content.ReadFromJsonAsync<Guid>();

        var reponseModifier = await client.PutAsJsonAsync($"/api/eleves/{eleveId}", new ModifierEleveRequeteApi(
            "Fatimata", "Souleymane", new DateTime(2012, 4, 1, 0, 0, 0, DateTimeKind.Utc), "Féminin"));
        Assert.Equal(HttpStatusCode.NoContent, reponseModifier.StatusCode);

        var reponseListe = await client.GetAsync("/api/eleves");
        reponseListe.EnsureSuccessStatusCode();
        var eleves = await reponseListe.Content.ReadFromJsonAsync<List<EleveDto>>();
        var eleveModifie = Assert.Single(eleves!, e => e.Id == eleveId);

        Assert.Equal("Fatimata", eleveModifie.Prenom);
        Assert.Equal("Souleymane", eleveModifie.Nom);
        Assert.Equal(new DateTime(2012, 4, 1, 0, 0, 0, DateTimeKind.Utc), eleveModifie.DateNaissance);
        Assert.Equal("MAT-modif1", eleveModifie.NumeroMatricule);
        Assert.Equal(statutId, eleveModifie.StatutEleveId);
    }

    [Fact]
    public async Task Modifier_un_eleve_inexistant_retourne_404()
    {
        var client = await ObtenirClientAuthentifieAsync("modif2");

        var reponse = await client.PutAsJsonAsync($"/api/eleves/{Guid.NewGuid()}", new ModifierEleveRequeteApi(
            "Fatimata", "Souleymane", new DateTime(2012, 4, 1, 0, 0, 0, DateTimeKind.Utc), null));

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
    }
}
