using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.DocumentsGeneres.Queries.ObtenirDocumentsGeneres;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Api.Tests;

[Collection("Api")]
public class DocumentsGeneresControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public DocumentsGeneresControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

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
        var reponseStatut = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"INS-{suffixe}", "Inscrit"));
        reponseStatut.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatut.Content.ReadFromJsonAsync<Guid>();

        var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi(
            $"MAT-{suffixe}", "Amina", "Souley", new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc), statutEleveId, null));
        reponseEleve.EnsureSuccessStatusCode();
        return await reponseEleve.Content.ReadFromJsonAsync<Guid>();
    }

    [Fact]
    public async Task Creer_puis_ObtenirListe_retourne_le_document_cree()
    {
        var client = await ObtenirClientAuthentifieAsync("doc-creer");
        var eleveId = await CreerEleveAsync(client, "doc-creer");

        var reponseCreer = await client.PostAsJsonAsync("/api/documents-generes", new CreerDocumentGenereRequeteApi(eleveId, "certificat_scolarite"));
        Assert.Equal(HttpStatusCode.Created, reponseCreer.StatusCode);
        var documentId = await reponseCreer.Content.ReadFromJsonAsync<Guid>();

        var documents = await client.GetFromJsonAsync<List<DocumentGenereDto>>("/api/documents-generes");
        var document = Assert.Single(documents!, d => d.Id == documentId);
        Assert.Equal("certificat_scolarite", document.TypeDocument);
        Assert.Null(document.CheminFichier);
        Assert.NotNull(document.GenerePar);
    }

    [Fact]
    public async Task ObtenirListe_filtre_par_eleve()
    {
        var client = await ObtenirClientAuthentifieAsync("doc-filtre");
        var eleve1Id = await CreerEleveAsync(client, "doc-filtre-1");
        var eleve2Id = await CreerEleveAsync(client, "doc-filtre-2");
        (await client.PostAsJsonAsync("/api/documents-generes", new CreerDocumentGenereRequeteApi(eleve1Id, "certificat_scolarite"))).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync("/api/documents-generes", new CreerDocumentGenereRequeteApi(eleve2Id, "attestation_reussite"))).EnsureSuccessStatusCode();

        var documents = await client.GetFromJsonAsync<List<DocumentGenereDto>>($"/api/documents-generes?eleveId={eleve1Id}");

        var document = Assert.Single(documents!);
        Assert.Equal(eleve1Id, document.EleveId);
    }

    [Fact]
    public async Task Creer_refuse_avec_404_un_eleve_dun_autre_etablissement()
    {
        var clientProprietaire = await ObtenirClientAuthentifieAsync("doc-proprietaire");
        var eleveProprietaireId = await CreerEleveAsync(clientProprietaire, "doc-proprietaire");

        var clientAutre = await ObtenirClientAuthentifieAsync("doc-autre");

        var reponse = await clientAutre.PostAsJsonAsync("/api/documents-generes", new CreerDocumentGenereRequeteApi(eleveProprietaireId, "certificat_scolarite"));

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
    }

    [Fact]
    public async Task Supprimer_retire_le_document_de_la_liste()
    {
        var client = await ObtenirClientAuthentifieAsync("doc-supprimer");
        var eleveId = await CreerEleveAsync(client, "doc-supprimer");
        var reponseCreer = await client.PostAsJsonAsync("/api/documents-generes", new CreerDocumentGenereRequeteApi(eleveId, "certificat_scolarite"));
        var documentId = await reponseCreer.Content.ReadFromJsonAsync<Guid>();

        var reponseSuppression = await client.DeleteAsync($"/api/documents-generes/{documentId}");

        Assert.Equal(HttpStatusCode.NoContent, reponseSuppression.StatusCode);
        var documents = await client.GetFromJsonAsync<List<DocumentGenereDto>>("/api/documents-generes");
        Assert.DoesNotContain(documents!, d => d.Id == documentId);
    }

    [Fact]
    public async Task Supprimer_refuse_avec_404_un_document_inexistant()
    {
        var client = await ObtenirClientAuthentifieAsync("doc-supprimer-404");

        var reponse = await client.DeleteAsync($"/api/documents-generes/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
    }
}
