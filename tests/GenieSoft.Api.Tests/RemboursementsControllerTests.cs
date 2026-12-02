using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GenieSoft.Api.Tests;

/// <summary>Finances, Travail 1b : le remboursement se fait en ligne, sous verrou de l'élève, jamais au-delà du crédit.</summary>
[Collection("Api")]
public class RemboursementsControllerTests
{
    private readonly GenieSoftApiFactory _fabrique;

    public RemboursementsControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

    /// <summary>Un frais de 100 000 payé puis annulé : 100 000 de crédit. Prépare l'école, l'élève et le mode de paiement.</summary>
    private async Task<(HttpClient Client, Guid EleveId, Guid ModeId)> EleveAvecCreditAsync(string suffixe)
    {
        var client = _fabrique.CreateClient();
        var amorcage = new HttpRequestMessage(HttpMethod.Post, "/api/amorcage/etablissement")
        {
            Content = JsonContent.Create(new AmorcerEtablissementCommand(
                "NE", $"École {suffixe}", Secteur.Public, $"admin.{suffixe}", "MotDePasseSolide123!", "Administrateur de Test"))
        };
        amorcage.Headers.Add("X-Cle-Amorcage", GenieSoftApiFactory.CleAmorcageDeTest);
        var etablissement = await (await client.SendAsync(amorcage)).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<AmorcerEtablissementResult>();
        var login = await (await client.PostAsJsonAsync("/api/auth/login",
                new AuthentifierUtilisateurCommand($"admin.{suffixe}", "MotDePasseSolide123!", etablissement!.EtablissementId)))
            .EnsureSuccessStatusCode().Content.ReadFromJsonAsync<AuthentifierUtilisateurResult>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);

        async Task<Guid> Creer(string url, object corps) =>
            await (await client.PostAsJsonAsync(url, corps)).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<Guid>();
        var statut = await Creer("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"INSCRIT-{suffixe}", "Inscrit"));
        var eleve = await Creer("/api/eleves", new CreerEleveRequeteApi(
            $"MAT-{suffixe}", "Awa", "Issa", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statut, null));
        var type = await Creer("/api/types-frais", new CreerTypeFraisRequeteApi($"Scolarité {suffixe}", null, true, true, null));
        var periode = await Creer("/api/periodes-frais", new CreerPeriodeFraisRequeteApi($"ANNUEL-{suffixe}", "Annuel"));
        var mode = await Creer("/api/modes-paiement", new CreerModePaiementRequeteApi($"ESPECES-{suffixe}", "Espèces"));
        await Creer("/api/annees-scolaires", new CreerAnneeScolaireRequeteApi(
            "2026-2027", new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc)));
        var echeancier = await Creer("/api/echeanciers", new CreerEcheancierRequeteApi(eleve, type, periode, 100_000m, null));
        (await client.PostAsJsonAsync("/api/paiements", new CreerPaiementRequeteApi(
            eleve, echeancier, 100_000m, DateTime.UtcNow, mode, null, $"REC-{suffixe}", null))).EnsureSuccessStatusCode();

        // Pas encore d'écran d'annulation : le frais est annulé directement en base.
        using (var portee = _fabrique.Services.CreateScope())
        {
            var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
            var frais = await contexte.Echeanciers.SingleAsync(e => e.Id == echeancier);
            frais.Annuler("Départ de l'élève", null, DateTime.UtcNow);
            await contexte.SaveChangesAsync();
        }
        return (client, eleve, mode);
    }

    private static CreerRemboursementRequeteApi Demande(Guid eleve, Guid mode, decimal montant, string piece) =>
        new(eleve, montant, "Départ de l'élève", DateTime.UtcNow, mode, piece);

    [Fact]
    public async Task Deux_remboursements_simultanes_ne_depassent_pas_le_credit()
    {
        var (client, eleve, mode) = await EleveAvecCreditAsync("remb-course");

        var reponses = await Task.WhenAll(
            client.PostAsJsonAsync("/api/remboursements", Demande(eleve, mode, 60_000m, "RB-1")),
            client.PostAsJsonAsync("/api/remboursements", Demande(eleve, mode, 60_000m, "RB-2")));

        Assert.Single(reponses, r => r.StatusCode == HttpStatusCode.OK);
        var refus = Assert.Single(reponses, r => r.StatusCode == HttpStatusCode.BadRequest);
        Assert.Contains("crédit", await refus.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Un_remboursement_dans_le_credit_est_accepte_puis_le_reste_seulement()
    {
        var (client, eleve, mode) = await EleveAvecCreditAsync("remb-reste");

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/remboursements", Demande(eleve, mode, 70_000m, "RB-1"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/remboursements", Demande(eleve, mode, 40_000m, "RB-2"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/remboursements", Demande(eleve, mode, 30_000m, "RB-3"))).StatusCode);
    }
}
