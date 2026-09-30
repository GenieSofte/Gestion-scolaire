using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Etablissements.Queries.ObtenirEtablissement;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Api.Tests;

[Collection("Api")]
public class EtablissementControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public EtablissementControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

    private async Task<HttpClient> ObtenirClientAuthentifieAsync(string suffixe)
    {
        var client = _fabrique.CreateClient();

        var requeteAmorcage = new HttpRequestMessage(HttpMethod.Post, "/api/amorcage/etablissement")
        {
            Content = JsonContent.Create(new AmorcerEtablissementCommand(
                "NE", $"École {suffixe}", Secteur.Prive, $"admin.{suffixe}", "MotDePasseSolide123!", "Administrateur de Test"))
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
    public async Task Obtenir_renvoie_le_secteur_defini_a_lamorcage()
    {
        var client = await ObtenirClientAuthentifieAsync("etab1");

        var dto = await client.GetFromJsonAsync<EtablissementDto>("/api/etablissement");

        Assert.Equal(Secteur.Prive, dto!.Secteur);
    }

    [Fact]
    public async Task ModifierIdentite_met_a_jour_les_champs_sans_changer_le_secteur()
    {
        var client = await ObtenirClientAuthentifieAsync("etab2");

        var reponse = await client.PutAsJsonAsync("/api/etablissement/identite", new ModifierIdentiteEtablissementRequeteApi(
            "CS Le Sahel — Site Niamey", "Niamey", "Niamey", "+22790000000", "contact@sahel.ne",
            "https://cdn.example/logo.png", "Amadou Sahel", "Directeur", "AG-2026-001"));
        Assert.Equal(HttpStatusCode.NoContent, reponse.StatusCode);

        var dto = await client.GetFromJsonAsync<EtablissementDto>("/api/etablissement");
        Assert.Equal("CS Le Sahel — Site Niamey", dto!.Nom);
        Assert.Equal("AG-2026-001", dto.NumeroAgrement);
        Assert.Equal(Secteur.Prive, dto.Secteur);
    }

    [Fact]
    public async Task ModifierIdentite_refuse_de_changer_un_numero_dagrement_deja_defini()
    {
        var client = await ObtenirClientAuthentifieAsync("etab5");
        var premiere = await client.PutAsJsonAsync("/api/etablissement/identite", new ModifierIdentiteEtablissementRequeteApi(
            "CS Le Sahel", null, null, null, null, null, null, null, "AG-2026-001"));
        Assert.Equal(HttpStatusCode.NoContent, premiere.StatusCode);

        var seconde = await client.PutAsJsonAsync("/api/etablissement/identite", new ModifierIdentiteEtablissementRequeteApi(
            "CS Le Sahel", null, null, null, null, null, null, null, "AG-2027-999"));

        Assert.Equal(HttpStatusCode.BadRequest, seconde.StatusCode);
        var dto = await client.GetFromJsonAsync<EtablissementDto>("/api/etablissement");
        Assert.Equal("AG-2026-001", dto!.NumeroAgrement);
    }

    [Fact]
    public async Task ModifierParametresAcademiques_met_a_jour_les_champs()
    {
        var client = await ObtenirClientAuthentifieAsync("etab3");

        var reponse = await client.PutAsJsonAsync("/api/etablissement/parametres-academiques",
            new ModifierParametresAcademiquesEtablissementRequeteApi(12m, 7, 45, false, false));
        Assert.Equal(HttpStatusCode.NoContent, reponse.StatusCode);

        var dto = await client.GetFromJsonAsync<EtablissementDto>("/api/etablissement");
        Assert.Equal(12m, dto!.SeuilMoyennePassage);
        Assert.Equal(7, dto.DelaiJustificationAbsenceJours);
        Assert.Equal(45, dto.CapaciteMaxClasse);
        Assert.False(dto.BlocageBulletinSiImpaye);
        Assert.False(dto.GenerationMatriculeAutomatique);
    }

    [Fact]
    public async Task ModifierParametresAcademiques_refuse_un_seuil_hors_de_0_a_20()
    {
        var client = await ObtenirClientAuthentifieAsync("etab4");

        var reponse = await client.PutAsJsonAsync("/api/etablissement/parametres-academiques",
            new ModifierParametresAcademiquesEtablissementRequeteApi(25m, 5, 60, true, true));

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
    }
}
