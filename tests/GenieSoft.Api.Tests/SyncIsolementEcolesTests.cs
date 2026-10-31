using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GenieSoft.Api.Tests;

/// <summary>
/// Audit de sécurité d'avant le pilote (2026-10-30, constat S-1), par la vraie route POST api/sync/push sur deux écoles : le serveur range
/// toujours la ligne poussée dans l'école du jeton, mais il acceptait qu'elle pointe sur des fiches d'une AUTRE école (inscription vers
/// l'élève et la classe de B). Chaque fiche liée doit désormais être de l'école de l'appelant, ou une donnée commune (ligne système).
/// </summary>
[Collection("Api")]
public class SyncIsolementEcolesTests
{
    private const string MotDePasse = "MotDePasseSolide123!";
    private readonly GenieSoftApiFactory _fabrique;

    public SyncIsolementEcolesTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

    private sealed record Scolarite(Guid StatutId, Guid AnneeId, Guid ClasseId, Guid EleveId, Guid InscriptionId);

    /// <summary>Une école amorcée et un client connecté avec son administrateur.</summary>
    private async Task<(HttpClient Client, Guid EtablissementId)> ConnecterAdministrateurAsync(string suffixe) =>
        await ConnecterAdministrateurAvecIdAsync(suffixe) is var (client, etablissementId, _) ? (client, etablissementId) : default;

    private async Task<(HttpClient Client, Guid EtablissementId, Guid AdministrateurId)> ConnecterAdministrateurAvecIdAsync(string suffixe)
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
        var amorce = (await reponseAmorcage.Content.ReadFromJsonAsync<AmorcerEtablissementResult>())!;
        var etablissementId = amorce.EtablissementId;

        var connexion = await client.PostAsJsonAsync("/api/auth/login", new AuthentifierUtilisateurCommand($"admin.{suffixe}", MotDePasse, etablissementId));
        connexion.EnsureSuccessStatusCode();
        var session = (await connexion.Content.ReadFromJsonAsync<AuthentifierUtilisateurResult>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
        return (client, etablissementId, amorce.UtilisateurId);
    }

    /// <summary>Statut, année, niveau, classe, élève et inscription d'une école, écrits directement en base.</summary>
    private async Task<Scolarite> CreerScolariteAsync(Guid etablissementId, string matricule)
    {
        using var portee = _fabrique.Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        var statut = new StatutEleve($"INS-{matricule}", "Inscrit", false, etablissementId);
        var annee = new AnneeScolaire(etablissementId, "2026-2027", new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2027, 7, 1, 0, 0, 0, DateTimeKind.Utc));
        var niveau = new NiveauClasse(etablissementId, "6e", Cycle.College);
        var classe = new Classe(etablissementId, "6e A", niveau.Id, annee.Id, Cycle.College, TypeEnseignement.General);
        var eleve = new Eleve(etablissementId, matricule, "Awa", "Test", new DateTime(2014, 1, 1, 0, 0, 0, DateTimeKind.Utc), statut.Id);
        var inscription = new Inscription(etablissementId, eleve.Id, annee.Id, classe.Id, TypeInscription.Nouvelle);
        contexte.AddRange(statut, annee, niveau, classe, eleve, inscription);
        await contexte.SaveChangesAsync();
        return new Scolarite(statut.Id, annee.Id, classe.Id, eleve.Id, inscription.Id);
    }

    private static async Task<ResultatChangementDto> PousserAsync(
        HttpClient client, string table, Guid id, string operation, Dictionary<string, object?> champs)
    {
        var maintenant = DateTime.UtcNow;
        var changement = new ChangementEntrantDto(Guid.NewGuid(), table, id, operation,
            champs.ToDictionary(c => c.Key, c => JsonSerializer.SerializeToElement(c.Value)),
            champs.ToDictionary(c => c.Key, _ => maintenant));
        var reponse = await client.PostAsJsonAsync("/api/sync/push", new PousserChangementsRequeteDto(Guid.NewGuid(), [changement], VersionProtocole: 2));
        reponse.EnsureSuccessStatusCode();
        return (await reponse.Content.ReadFromJsonAsync<PousserChangementsReponseDto>())!.Resultats.Single();
    }

    [Fact]
    public async Task Une_ecole_ne_cree_pas_une_inscription_vers_l_eleve_et_la_classe_d_une_autre()
    {
        var (clientA, _) = await ConnecterAdministrateurAsync("isolea1");
        var (_, idB) = await ConnecterAdministrateurAsync("isoleb1");
        var ecoleB = await CreerScolariteAsync(idB, "B-001");
        var inscriptionId = Guid.NewGuid();

        var resultat = await PousserAsync(clientA, "inscription", inscriptionId, "Creation", new()
        {
            ["EleveId"] = ecoleB.EleveId, ["AnneeScolaireId"] = ecoleB.AnneeId, ["ClasseId"] = ecoleB.ClasseId,
            ["TypeInscription"] = (int)TypeInscription.Nouvelle,
        });

        Assert.Equal("Rejete", resultat.Statut);
        using var portee = _fabrique.Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        Assert.False(await contexte.Set<Inscription>().AnyAsync(i => i.Id == inscriptionId));
    }

    /// <summary>Même contrôle à la modification : la ligne reste celle de l'école A, mais le lien poussé vise une fiche de B.</summary>
    [Fact]
    public async Task Une_ecole_ne_donne_pas_a_son_eleve_le_statut_d_une_autre()
    {
        var (clientA, idA) = await ConnecterAdministrateurAsync("isolea2");
        var (_, idB) = await ConnecterAdministrateurAsync("isoleb2");
        var ecoleA = await CreerScolariteAsync(idA, "A-002");
        var ecoleB = await CreerScolariteAsync(idB, "B-002");

        var resultat = await PousserAsync(clientA, "eleve", ecoleA.EleveId, "Modification", new() { ["StatutEleveId"] = ecoleB.StatutId });

        Assert.Equal("Rejete", resultat.Statut);
        using var portee = _fabrique.Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        Assert.Equal(ecoleA.StatutId, (await contexte.Set<Eleve>().SingleAsync(e => e.Id == ecoleA.EleveId)).StatutEleveId);
    }

    [Fact]
    public async Task Un_eleve_ne_porte_pas_le_statut_d_une_autre_ecole()
    {
        var (clientA, _) = await ConnecterAdministrateurAsync("isolea3");
        var (_, idB) = await ConnecterAdministrateurAsync("isoleb3");
        var ecoleB = await CreerScolariteAsync(idB, "B-003");
        var eleveId = Guid.NewGuid();

        var resultat = await PousserAsync(clientA, "eleve", eleveId, "Creation", new()
        {
            ["NumeroMatricule"] = "A-003", ["Prenom"] = "Moussa", ["Nom"] = "Test",
            ["DateNaissance"] = new DateTime(2014, 1, 1, 0, 0, 0, DateTimeKind.Utc), ["StatutEleveId"] = ecoleB.StatutId,
        });

        Assert.Equal("Rejete", resultat.Statut);
        using var portee = _fabrique.Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        Assert.False(await contexte.Set<Eleve>().AnyAsync(e => e.Id == eleveId));
    }

    /// <summary>Lien que le schéma ne déclare pas comme clé étrangère (liste complémentaire du contrôle) : l'auteur d'une suppression.</summary>
    [Fact]
    public async Task L_auteur_d_une_suppression_n_est_pas_un_compte_d_une_autre_ecole()
    {
        var (clientA, idA) = await ConnecterAdministrateurAsync("isolea5");
        var (_, _, administrateurB) = await ConnecterAdministrateurAvecIdAsync("isoleb5");
        var ecoleA = await CreerScolariteAsync(idA, "A-005");

        await PousserAsync(clientA, "eleve", ecoleA.EleveId, "Modification", new() { ["SupprimeParId"] = administrateurB });

        // AUDIT Y10 : SupprimeParId n'est plus lu d'un poste ; le serveur l'écarte au lieu de rejeter le changement.
        using var portee = _fabrique.Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        var eleve = await contexte.Set<GenieSoft.Domain.Entities.Eleve>().AsNoTracking().SingleAsync(e => e.Id == ecoleA.EleveId);
        Assert.NotEqual(administrateurB, eleve.SupprimeParId);
    }

    /// <summary>Garde-fou : une colonne qui désigne une fiche sans être une clé étrangère du schéma échapperait au contrôle. Toute nouvelle
    /// colonne de ce genre fait échouer ce test, tant qu'elle n'est pas ajoutée à ControleReferencesEtablissementEf.LiensSansCle (ou ici,
    /// avec la raison, si elle ne désigne aucune fiche d'une école).</summary>
    [Fact]
    public void Chaque_colonne_de_lien_est_couverte_par_le_controle()
    {
        string[] horsControle =
        [
            "AcceptationConditions.EtablissementId", // imposé par le serveur à la création (ForcerEtablissement)
            "JournalAudit.EntiteId",                 // désigne une ligne de n'importe quelle table : simple trace, aucun lien suivi
            "JournalConflit.EnregistrementId", "JournalConflit.JournalAuditId", // jamais écrit par un poste
            "Utilisateur.TamponSecurite",            // jeton de révocation, pas un lien ; table refusée à la poussée
        ];
        using var portee = _fabrique.Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        var nonCouvertes = new List<string>();
        foreach (var type in contexte.Model.GetEntityTypes().Where(t => GenieSoft.Domain.Common.EntitesSynchronisables.ObtenirType(t.ClrType.Name.ToLowerInvariant()) is not null))
        {
            var cles = type.GetForeignKeys().SelectMany(c => c.Properties).Select(p => p.Name).ToHashSet();
            foreach (var colonne in type.GetProperties().Where(p => (p.ClrType == typeof(Guid) || p.ClrType == typeof(Guid?)) && p.Name != "Id"))
            {
                var nom = $"{type.ClrType.Name}.{colonne.Name}";
                var complementaire = GenieSoft.Persistence.Commun.ControleReferencesEtablissementEf.LiensSansCle
                    .Any(l => l.Porteur.IsAssignableFrom(type.ClrType) && l.Colonne == colonne.Name);
                if (!cles.Contains(colonne.Name) && !complementaire && !horsControle.Contains(nom)) nonCouvertes.Add(nom);
            }
        }

        Assert.Empty(nonCouvertes);
    }

    /// <summary>Pas de faux refus : les fiches de sa propre école et une donnée commune à toutes les écoles restent acceptées.</summary>
    [Fact]
    public async Task Une_ecole_lie_librement_ses_propres_fiches_et_les_donnees_communes()
    {
        var (clientA, idA) = await ConnecterAdministrateurAsync("isolea4");
        var ecoleA = await CreerScolariteAsync(idA, "A-004");
        Guid statutCommunId;
        using (var portee = _fabrique.Services.CreateScope())
        {
            var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
            var statutCommun = new StatutEleve("COMMUN-ISOLE4", "Commun", true, null);
            contexte.Add(statutCommun);
            await contexte.SaveChangesAsync();
            statutCommunId = statutCommun.Id;
        }

        var nouvelEleveId = Guid.NewGuid();
        var eleve = await PousserAsync(clientA, "eleve", nouvelEleveId, "Creation", new()
        {
            ["NumeroMatricule"] = "A-004-B", ["Prenom"] = "Hawa", ["Nom"] = "Test",
            ["DateNaissance"] = new DateTime(2014, 1, 1, 0, 0, 0, DateTimeKind.Utc), ["StatutEleveId"] = statutCommunId,
        });
        var inscription = await PousserAsync(clientA, "inscription", Guid.NewGuid(), "Creation", new()
        {
            ["EleveId"] = nouvelEleveId, ["AnneeScolaireId"] = ecoleA.AnneeId, ["ClasseId"] = ecoleA.ClasseId,
            ["TypeInscription"] = (int)TypeInscription.Nouvelle,
        });

        Assert.Equal("Applique", eleve.Statut);
        Assert.Equal("Applique", inscription.Statut);
    }
}
