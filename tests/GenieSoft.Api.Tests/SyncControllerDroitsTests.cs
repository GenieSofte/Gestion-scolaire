using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence;
using GenieSoft.Infrastructure.Security;
using GenieSoft.Persistence.Commun.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GenieSoft.Api.Tests;

/// <summary>
/// Synchronisation fermée par défaut (plan du 2026-10-28, tâche 5), par la vraie route POST api/sync/push et un vrai jeton : un compte
/// Enseignant qui pousse à la main ce qu'aucun écran ne lui permet est refusé par le serveur, et rien n'est écrit.
/// </summary>
[Collection("Api")]
public class SyncControllerDroitsTests
{
    private const string MotDePasse = "MotDePasseSolide123!";
    private readonly GenieSoftApiFactory _fabrique;

    public SyncControllerDroitsTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

    /// <summary>Une école amorcée, un compte Enseignant ajouté en base, et un client connecté avec ce compte.</summary>
    private async Task<(HttpClient Client, Guid EtablissementId)> ConnecterUnEnseignantAsync(string suffixe)
    {
        var client = _fabrique.CreateClient();
        var amorcage = new HttpRequestMessage(HttpMethod.Post, "/api/amorcage/etablissement")
        {
            Content = JsonContent.Create(new AmorcerEtablissementCommand(
                "NE", $"École {suffixe}", Secteur.Public, $"admin.{suffixe}", MotDePasse, "Administrateur de Test")),
        };
        amorcage.Headers.Add("X-Cle-Amorcage", GenieSoftApiFactory.CleAmorcageDeTest);
        var reponseAmorcage = await client.SendAsync(amorcage);
        reponseAmorcage.EnsureSuccessStatusCode();
        var etablissementId = (await reponseAmorcage.Content.ReadFromJsonAsync<AmorcerEtablissementResult>())!.EtablissementId;

        using (var portee = _fabrique.Services.CreateScope())
        {
            var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
            var enseignant = new Utilisateur(etablissementId, $"prof.{suffixe}", new PasswordHasher().Hacher(MotDePasse), "Enseignant de Test");
            contexte.Utilisateurs.Add(enseignant);
            contexte.Set<UtilisateurRole>().Add(new UtilisateurRole(etablissementId, enseignant.Id, RoleConfiguration.IdRoleEnseignant, true, null));
            await contexte.SaveChangesAsync();
        }

        var connexion = await client.PostAsJsonAsync("/api/auth/login", new AuthentifierUtilisateurCommand($"prof.{suffixe}", MotDePasse, etablissementId));
        connexion.EnsureSuccessStatusCode();
        var session = (await connexion.Content.ReadFromJsonAsync<AuthentifierUtilisateurResult>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
        return (client, etablissementId);
    }

    private static async Task<ResultatChangementDto> PousserAsync(HttpClient client, string table, Dictionary<string, object?> champs)
    {
        var maintenant = DateTime.UtcNow;
        var changement = new ChangementEntrantDto(Guid.NewGuid(), table, Guid.NewGuid(), "Creation",
            champs.ToDictionary(c => c.Key, c => JsonSerializer.SerializeToElement(c.Value)),
            champs.ToDictionary(c => c.Key, _ => maintenant));

        var reponse = await client.PostAsJsonAsync("/api/sync/push", new PousserChangementsRequeteDto(Guid.NewGuid(), [changement], VersionProtocole: 2));
        reponse.EnsureSuccessStatusCode();
        return (await reponse.Content.ReadFromJsonAsync<PousserChangementsReponseDto>())!.Resultats.Single();
    }

    [Fact]
    public async Task Un_enseignant_ne_peut_pas_pousser_un_faux_paiement()
    {
        var (client, etablissementId) = await ConnecterUnEnseignantAsync("fauxpaiement");
        var eleveId = Guid.NewGuid();

        var resultat = await PousserAsync(client, "paiement", new()
        {
            ["EleveId"] = eleveId, ["EcheancierId"] = Guid.NewGuid(), ["Montant"] = 150000m, ["DatePaiement"] = DateTime.UtcNow,
            ["ModePaiementId"] = Guid.NewGuid(), ["EnregistrePar"] = Guid.NewGuid(),
        });

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Contains("permission", resultat.Motif);
        using var portee = _fabrique.Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        Assert.False(await contexte.Set<Paiement>().IgnoreQueryFilters().AnyAsync(p => p.EtablissementId == etablissementId && p.EleveId == eleveId));
    }

    [Fact]
    public async Task Un_enseignant_ne_peut_pas_s_attribuer_un_droit()
    {
        var (client, _) = await ConnecterUnEnseignantAsync("elevation");

        var resultat = await PousserAsync(client, "rolepermission", new()
        {
            ["RoleId"] = RoleConfiguration.IdRoleEnseignant, ["PermissionId"] = PermissionConfiguration.IdUtilisateurCreer,
        });

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Contains("rôles et les droits", resultat.Motif);
        using var portee = _fabrique.Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        Assert.False(await contexte.Set<RolePermission>().IgnoreQueryFilters()
            .AnyAsync(rp => rp.RoleId == RoleConfiguration.IdRoleEnseignant && rp.PermissionId == PermissionConfiguration.IdUtilisateurCreer));
    }

    /// <summary>Revue du lot Enseignant (2026-10-30) : le statut d'une évaluation est contrôlé par le serveur réel, avant même le périmètre.</summary>
    [Fact]
    public async Task Un_enseignant_ne_pousse_pas_une_evaluation_deja_validee()
    {
        var (client, etablissementId) = await ConnecterUnEnseignantAsync("autovalidation");
        var evaluationId = Guid.NewGuid();
        var maintenant = DateTime.UtcNow;
        var champs = new Dictionary<string, object?>
        {
            ["PeriodeId"] = Guid.NewGuid(), ["ClasseId"] = Guid.NewGuid(), ["MatiereId"] = Guid.NewGuid(), ["EnseignantId"] = Guid.NewGuid(),
            ["TypeEvaluationId"] = Guid.NewGuid(), ["Nom"] = "Devoir", ["DateEvaluation"] = maintenant.Date, ["Statut"] = (int)StatutEvaluation.Validee,
        };
        var changement = new ChangementEntrantDto(Guid.NewGuid(), "evaluation", evaluationId, "Creation",
            champs.ToDictionary(c => c.Key, c => JsonSerializer.SerializeToElement(c.Value)), champs.ToDictionary(c => c.Key, _ => maintenant));

        var reponse = await client.PostAsJsonAsync("/api/sync/push", new PousserChangementsRequeteDto(Guid.NewGuid(), [changement], VersionProtocole: 2));
        reponse.EnsureSuccessStatusCode();
        var resultat = (await reponse.Content.ReadFromJsonAsync<PousserChangementsReponseDto>())!.Resultats.Single();

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Contains("Seule la direction peut valider", resultat.Motif);
        using var portee = _fabrique.Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        Assert.False(await contexte.Set<Evaluation>().IgnoreQueryFilters().AnyAsync(e => e.Id == evaluationId && e.EtablissementId == etablissementId));
    }

    [Fact]
    public async Task Un_enseignant_n_ecrit_pas_d_appreciation_hors_de_ses_cours()
    {
        var (client, _) = await ConnecterUnEnseignantAsync("appreciation");

        var resultat = await PousserAsync(client, "appreciationmatiere", new()
        {
            ["EleveId"] = Guid.NewGuid(), ["MatiereId"] = Guid.NewGuid(), ["PeriodeId"] = Guid.NewGuid(), ["Texte"] = "Élève à surveiller",
        });

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Equal(GenieSoft.Domain.Regles.PerimetreEnseignant.MessageHorsCours, resultat.Motif);
    }
}
