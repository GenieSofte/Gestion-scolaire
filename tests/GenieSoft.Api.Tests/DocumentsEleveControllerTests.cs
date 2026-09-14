using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.DocumentsEleve.Queries.ObtenirDocumentsEleve;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Api.Tests;

[Collection("Api")]
public class DocumentsEleveControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public DocumentsEleveControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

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
        var reponseStatutEleve = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"INSCRIT-{suffixe}", "Inscrit"));
        reponseStatutEleve.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatutEleve.Content.ReadFromJsonAsync<Guid>();

        var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi(
            $"MAT-{suffixe}", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutEleveId, null));
        reponseEleve.EnsureSuccessStatusCode();
        return await reponseEleve.Content.ReadFromJsonAsync<Guid>();
    }

    [Fact]
    public async Task Creer_refuse_avec_404_un_type_document_dun_autre_etablissement()
    {
        var clientProprietaire = await ObtenirClientAuthentifieAsync("docs-proprietaire");
        var reponseTypeAutre = await clientProprietaire.PostAsJsonAsync("/api/types-document", new CreerTypeDocumentRequeteApi("Type privé", true));
        reponseTypeAutre.EnsureSuccessStatusCode();
        var typeDocumentAutreEtablissementId = await reponseTypeAutre.Content.ReadFromJsonAsync<Guid>();

        var client = await ObtenirClientAuthentifieAsync("docs-attaquant");
        var eleveId = await CreerEleveAsync(client, "docs-attaquant");

        var reponse = await client.PostAsJsonAsync("/api/documents-eleve", new CreerDocumentEleveRequeteApi(eleveId, typeDocumentAutreEtablissementId, true, null));

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
    }

    [Fact]
    public async Task Creer_puis_ObtenirListe_retourne_le_document_cree()
    {
        var client = await ObtenirClientAuthentifieAsync("docs1");
        var eleveId = await CreerEleveAsync(client, "docs1");

        var reponseType = await client.PostAsJsonAsync("/api/types-document", new CreerTypeDocumentRequeteApi("Acte de naissance", true));
        reponseType.EnsureSuccessStatusCode();
        var typeDocumentId = await reponseType.Content.ReadFromJsonAsync<Guid>();

        var reponseDocument = await client.PostAsJsonAsync("/api/documents-eleve", new CreerDocumentEleveRequeteApi(eleveId, typeDocumentId, true, "/documents/acte.pdf"));
        Assert.Equal(HttpStatusCode.Created, reponseDocument.StatusCode);

        var reponseListe = await client.GetAsync("/api/documents-eleve");
        reponseListe.EnsureSuccessStatusCode();
        var documents = await reponseListe.Content.ReadFromJsonAsync<List<DocumentEleveDto>>();

        var document = Assert.Single(documents!);
        Assert.Equal("/documents/acte.pdf", document.CheminFichier);
    }

    [Fact]
    public async Task Creer_avec_Fourni_true_et_CheminFichier_null_retourne_les_bonnes_valeurs()
    {
        var client = await ObtenirClientAuthentifieAsync("docs-fourni");
        var eleveId = await CreerEleveAsync(client, "docs-fourni");

        var reponseType = await client.PostAsJsonAsync("/api/types-document", new CreerTypeDocumentRequeteApi("Diplôme", true));
        reponseType.EnsureSuccessStatusCode();
        var typeDocumentId = await reponseType.Content.ReadFromJsonAsync<Guid>();

        var reponseDocument = await client.PostAsJsonAsync("/api/documents-eleve", new CreerDocumentEleveRequeteApi(eleveId, typeDocumentId, true, null));
        Assert.Equal(HttpStatusCode.Created, reponseDocument.StatusCode);

        var reponseListe = await client.GetAsync("/api/documents-eleve");
        reponseListe.EnsureSuccessStatusCode();
        var documents = await reponseListe.Content.ReadFromJsonAsync<List<DocumentEleveDto>>();

        var document = Assert.Single(documents!);
        Assert.True(document.Fourni);
        Assert.Null(document.CheminFichier);
    }
}
