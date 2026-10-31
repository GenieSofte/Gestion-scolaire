using System.Net;
using System.Net.Http.Json;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

[CollectionDefinition("Auteur des saisies", DisableParallelization = true)]
public sealed class CollectionAuteurDesSaisies;

/// <summary>AUDIT Y11 : sur un poste partagé, les saisies de A ne partent jamais avec le jeton et les droits de B.</summary>
[Collection("Auteur des saisies")]
public class MoteurSynchronisationAuteurTests : IDisposable
{
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();

    private readonly List<string> _fichiers = new();
    private readonly List<GenieSoftLocalDbContext> _contextes = new();

    public void Dispose()
    {
        AuteurSaisies.UtilisateurId = null;
        foreach (var c in _contextes) c.Dispose();
        SqliteConnection.ClearAllPools();
        foreach (var f in _fichiers)
        {
            foreach (var suffixe in new[] { "", "-wal", "-shm", "-journal" })
            {
                if (File.Exists(f + suffixe)) File.Delete(f + suffixe);
            }
        }
    }

    private GenieSoftLocalDbContext CreerBase()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-auteur-{Guid.NewGuid()}.db");
        _fichiers.Add(chemin);
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        contexte.Database.EnsureCreated();
        MigrationsLocales.Appliquer(contexte);
        _contextes.Add(contexte);
        return contexte;
    }

    private sealed class ServeurFactice : HttpMessageHandler
    {
        public List<Guid> IdsRecus { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage requete, CancellationToken ct)
        {
            if (requete.RequestUri!.AbsolutePath.EndsWith("api/sync/push"))
            {
                var corps = await requete.Content!.ReadFromJsonAsync<PousserChangementsRequeteDto>(cancellationToken: ct);
                IdsRecus.AddRange(corps!.Changements.Select(c => c.IdChangementClient));
                var reponse = new PousserChangementsReponseDto(corps.Changements.Select(c => new ResultatChangementDto(c.IdChangementClient, "Applique", null)).ToList());
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(reponse) };
            }

            if (requete.RequestUri.AbsolutePath.EndsWith("api/sync/pull"))
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new TirerChangementsReponseDto(new List<ChangementEntrantDto>(), 5, PlusDeChangements: false)),
                };
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }
    }

    private static ChangementSortant Ligne(Guid? auteur, string table = "eleve", string operation = "Creation", Guid? enregistrement = null, string champs = "{}") =>
        new(table, enregistrement ?? Guid.NewGuid(), operation, champs, "{}", DateTime.UtcNow, auteur);

    private static async Task<ServeurFactice> SynchroniserEnTantQue(GenieSoftLocalDbContext contexte, Guid connecte)
    {
        var serveur = new ServeurFactice();
        using var client = new HttpClient(serveur) { BaseAddress = new Uri("http://localhost/") };
        await new MoteurSynchronisation(contexte).SynchroniserAsync(Guid.NewGuid(), client, 0, TestContext.Current.CancellationToken, connecte);
        return serveur;
    }

    /// <summary>Le moteur vide son suivi après la réception : seule la base dit l'état réel d'une ligne.</summary>
    private static Task<ChangementSortant> Relire(GenieSoftLocalDbContext contexte, ChangementSortant ligne) =>
        contexte.ChangementsSortants.AsNoTracking().SingleAsync(c => c.Id == ligne.Id, TestContext.Current.CancellationToken);

    [Fact]
    public async Task La_saisie_de_A_reste_en_attente_quand_B_synchronise()
    {
        var contexte = CreerBase();
        var deA = Ligne(A);
        var deB = Ligne(B);
        contexte.ChangementsSortants.AddRange(deA, deB);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

        var serveur = await SynchroniserEnTantQue(contexte, B);

        Assert.Equal(new[] { deB.Id }, serveur.IdsRecus);
        var relue = await Relire(contexte, deA);
        Assert.False(relue.EstEnvoye);
        Assert.False(relue.EnQuarantaine);
        Assert.Equal(0, relue.NbTentatives);
    }

    [Fact]
    public async Task La_saisie_de_A_part_quand_A_se_reconnecte()
    {
        var contexte = CreerBase();
        var deA = Ligne(A);
        contexte.ChangementsSortants.Add(deA);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

        await SynchroniserEnTantQue(contexte, B);
        var serveur = await SynchroniserEnTantQue(contexte, A);

        Assert.Equal(new[] { deA.Id }, serveur.IdsRecus);
        Assert.True((await Relire(contexte, deA)).EstEnvoye);
    }

    /// <summary>Saisies d'avant la mise à jour : auteur inconnu. Les retenir bloquerait pour toujours le travail déjà fait sur ce poste.</summary>
    [Fact]
    public async Task Une_saisie_sans_auteur_connu_part_avec_la_personne_connectee()
    {
        var contexte = CreerBase();
        var ancienne = Ligne(null);
        contexte.ChangementsSortants.Add(ancienne);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

        var serveur = await SynchroniserEnTantQue(contexte, B);

        Assert.Equal(new[] { ancienne.Id }, serveur.IdsRecus);
    }

    /// <summary>Le serveur ne connaît pas encore la fiche de A : envoyée, la saisie de B serait rejetée jusqu'à la quarantaine.</summary>
    [Fact]
    public async Task La_saisie_de_B_liee_a_une_creation_retenue_de_A_attend_avec_elle()
    {
        var contexte = CreerBase();
        var eleveDeA = Guid.NewGuid();
        var creation = Ligne(A, "eleve", "Creation", eleveDeA);
        var liee = Ligne(B, "paiement", "Creation", champs: $$"""{"EleveId":"{{eleveDeA}}"}""");
        var independante = Ligne(B, "classe");
        contexte.ChangementsSortants.AddRange(creation, liee, independante);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

        var serveur = await SynchroniserEnTantQue(contexte, B);

        Assert.Equal(new[] { independante.Id }, serveur.IdsRecus);
        var relue = await Relire(contexte, liee);
        Assert.False(relue.EstEnvoye);
        Assert.Equal(0, relue.NbTentatives);
    }

    [Fact]
    public async Task La_modification_par_B_d_une_fiche_retenue_de_A_attend_avec_elle()
    {
        var contexte = CreerBase();
        var eleveDeA = Guid.NewGuid();
        var modification = Ligne(B, "eleve", "Modification", eleveDeA);
        contexte.ChangementsSortants.AddRange(Ligne(A, "eleve", "Creation", eleveDeA), modification);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

        var serveur = await SynchroniserEnTantQue(contexte, B);

        Assert.Empty(serveur.IdsRecus);
        Assert.False((await Relire(contexte, modification)).EstEnvoye);
    }

    /// <summary>A crée l'élève, B lui crée un paiement, B crée le reçu de ce paiement : la chaîne entière attend A.</summary>
    [Fact]
    public async Task Une_saisie_liee_a_une_saisie_retenue_par_ricochet_attend_aussi()
    {
        var contexte = CreerBase();
        var eleveDeA = Guid.NewGuid();
        var classeDeB = Guid.NewGuid();
        var niveau = Ligne(B, "classe", "Creation", classeDeB, $$"""{"EleveId":"{{eleveDeA}}"}""");
        var inscription = Ligne(B, "inscription", champs: $$"""{"ClasseId":"{{classeDeB}}"}""");
        contexte.ChangementsSortants.AddRange(Ligne(A, "eleve", "Creation", eleveDeA), niveau, inscription);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

        var serveur = await SynchroniserEnTantQue(contexte, B);

        Assert.Empty(serveur.IdsRecus);
    }

    [Fact]
    public async Task Une_saisie_enregistree_porte_l_auteur_connecte()
    {
        var contexte = CreerBase();
        AuteurSaisies.UtilisateurId = A;
        contexte.Eleves.Add(new Eleve(Guid.NewGuid(), "NE-TEST-0001", "Aminata", "Souleymane", new DateTime(2012, 3, 12), Guid.NewGuid()));
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

        var ligne = await contexte.ChangementsSortants.SingleAsync(TestContext.Current.CancellationToken);

        Assert.Equal(A, ligne.AuteurId);
    }

    [Fact]
    public async Task L_auteur_est_conserve_dans_la_base_du_poste()
    {
        var contexte = CreerBase();
        contexte.ChangementsSortants.Add(Ligne(A));
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        contexte.ChangeTracker.Clear();

        var ligne = await contexte.ChangementsSortants.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);

        Assert.Equal(A, ligne.AuteurId);
    }

    /// <summary>Un poste déjà installé : ses saisies en attente survivent à la mise à jour, sans auteur connu.</summary>
    [Fact]
    public async Task La_migration_garde_les_saisies_en_attente_d_un_poste_existant()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-auteur-{Guid.NewGuid()}.db");
        _fichiers.Add(chemin);
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        _contextes.Add(contexte);
        var migrateur = contexte.GetService<IMigrator>();
        await migrateur.MigrateAsync("20261029010409_DroitsComptable", TestContext.Current.CancellationToken);
        var id = Guid.NewGuid();
        await contexte.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO changement_sortant (Id, NomTable, EnregistrementId, TypeOperation, ChampsJson, HorodatagesChampsJson, DateEnregistrement, EstEnvoye, NbTentatives, EnQuarantaine) VALUES ({id}, 'eleve', {Guid.NewGuid()}, 'Creation', '{{}}', '{{}}', {DateTime.UtcNow}, 0, 0, 0)",
            TestContext.Current.CancellationToken);

        await migrateur.MigrateAsync(cancellationToken: TestContext.Current.CancellationToken);

        var ligne = await contexte.ChangementsSortants.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(id, ligne.Id);
        Assert.Null(ligne.AuteurId);
    }

    [Fact]
    public async Task Le_repository_compte_les_saisies_des_autres_comptes()
    {
        var contexte = CreerBase();
        contexte.ChangementsSortants.AddRange(Ligne(A), Ligne(A), Ligne(B), Ligne(null));
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

        var nombre = await new LocalChangementSortantRepository(contexte).ObtenirNombreEnAttenteAutresComptesAsync(B, TestContext.Current.CancellationToken);

        Assert.Equal(2, nombre);
    }
}
