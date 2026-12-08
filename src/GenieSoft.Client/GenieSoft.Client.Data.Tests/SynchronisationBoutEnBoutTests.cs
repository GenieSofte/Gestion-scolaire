using System.Net.Http.Headers;
using System.Net.Http.Json;
using GenieSoft.Api.Controllers;
using GenieSoft.Application.Amorcage.Commands.AmorcerEtablissement;
using GenieSoft.Application.Appareils.Queries.ObtenirAppareils;
using GenieSoft.Application.JournauxSynchronisation.Queries.ObtenirJournauxSynchronisation;
using GenieSoft.Application.Utilisateurs.Commands.AuthentifierUtilisateur;
using GenieSoft.Application.Utilisateurs.Commands.CreerUtilisateur;
using GenieSoft.Domain.Enums;
using GenieSoft.Persistence.Commun.Configurations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

/// <summary>Preuve demandée par la feuille de route de synchronisation
/// (étape 4) : un élève créé hors-ligne sur un appareil arrive, après
/// synchronisation, sur un second appareil qui n'a jamais vu cet élève.</summary>
[Collection("Synchronisation")]
public class SynchronisationBoutEnBoutTests
{
    private readonly SynchronisationApiFactory _fabrique;

    public SynchronisationBoutEnBoutTests(SynchronisationApiFactory fabrique) => _fabrique = fabrique;

    private static GenieSoftLocalDbContext CreerBaseLocale(out string cheminFichier)
    {
        cheminFichier = Path.Combine(Path.GetTempPath(), $"geniesoft-e2e-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(cheminFichier));
        contexte.Database.EnsureCreated();
        return contexte;
    }

    private async Task<(HttpClient client, Guid etablissementId)> ObtenirClientAuthentifieAsync(string suffixe)
    {
        var client = _fabrique.CreateClient();

        var requeteAmorcage = new HttpRequestMessage(HttpMethod.Post, "/api/amorcage/etablissement")
        {
            Content = JsonContent.Create(new AmorcerEtablissementCommand(
                "NE", $"École {suffixe}", Secteur.Public, $"admin.{suffixe}", "MotDePasseSolide123!", "Administrateur de Test"))
        };
        requeteAmorcage.Headers.Add("X-Cle-Amorcage", SynchronisationApiFactory.CleAmorcageDeTest);
        var reponseAmorcage = await client.SendAsync(requeteAmorcage, TestContext.Current.CancellationToken);
        reponseAmorcage.EnsureSuccessStatusCode();
        var etablissement = await reponseAmorcage.Content.ReadFromJsonAsync<AmorcerEtablissementResult>(TestContext.Current.CancellationToken);

        var reponseLogin = await client.PostAsJsonAsync("/api/auth/login",
            new AuthentifierUtilisateurCommand($"admin.{suffixe}", "MotDePasseSolide123!", etablissement!.EtablissementId),
            TestContext.Current.CancellationToken);
        reponseLogin.EnsureSuccessStatusCode();
        var resultatLogin = await reponseLogin.Content.ReadFromJsonAsync<AuthentifierUtilisateurResult>(TestContext.Current.CancellationToken);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", resultatLogin!.Token);
        return (client, etablissement.EtablissementId);
    }

    [Fact]
    public async Task Un_eleve_cree_hors_ligne_sur_un_appareil_arrive_sur_un_2e_appareil_apres_synchro()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseStatut = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"ACTIF-{suffixe}", "Actif"), TestContext.Current.CancellationToken);
        reponseStatut.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatut.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        // Appareil A : crée un élève hors-ligne, synchronise
        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var eleve = new GenieSoft.Domain.Entities.Eleve(
            etablissementId, $"NE-TEST-{suffixe}", "Test", "BoutEnBout", new DateTime(2012, 1, 1), statutEleveId);
        var eleveIdCreeParA = eleve.Id;
        contexteA.Eleves.Add(eleve);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);
        Assert.True(resultatA.NouveauCurseur >= 0);

        // Appareil B : synchronise, doit recevoir l'élève créé par A
        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var eleveRecuParB = await contexteB.Eleves.FirstOrDefaultAsync(e => e.Id == eleveIdCreeParA, TestContext.Current.CancellationToken);
        Assert.NotNull(eleveRecuParB);
        Assert.Equal("Test", eleveRecuParB!.Prenom);
        Assert.Equal("BoutEnBout", eleveRecuParB.Nom);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    /// <summary>Depuis le correctif sécurité du 2026-10-17, "utilisateur"/"utilisateurrole"
    /// sont rejetés intégralement au push (même raisonnement que "appareil", cf.
    /// PousserChangementsHandler) : un utilisateur ne se crée plus par la synchro
    /// générique, seulement par l'endpoint dédié POST /api/utilisateurs, qui assigne
    /// le rôle ET génère le mot de passe temporaire. Remplace l'ancienne version (qui
    /// créait l'utilisateur et son rôle localement puis les poussait, un chemin
    /// désormais rejeté) : vérifie que les deux arrivent par simple PULL sur un 2e
    /// appareil qui ne les a jamais vus, avec le mot de passe généré par le serveur.</summary>
    [Fact]
    public async Task Un_utilisateur_cree_par_l_endpoint_dedie_arrive_sur_un_2e_appareil_et_reste_authentifiable()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseCreation = await client.PostAsJsonAsync("/api/utilisateurs",
            new CreerUtilisateurRequeteApi($"nouveau.{suffixe}", "Nouvel Utilisateur", RoleConfiguration.IdRoleAdministrateur),
            TestContext.Current.CancellationToken);
        reponseCreation.EnsureSuccessStatusCode();
        var resultatCreation = await reponseCreation.Content.ReadFromJsonAsync<CreerUtilisateurResult>(TestContext.Current.CancellationToken);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var utilisateurRecuParB = await contexteB.Utilisateurs.FirstOrDefaultAsync(
            u => u.Id == resultatCreation!.Id, TestContext.Current.CancellationToken);
        Assert.NotNull(utilisateurRecuParB);
        Assert.Equal($"nouveau.{suffixe}", utilisateurRecuParB!.NomUtilisateur);
        Assert.True(new LocalPasswordHasher().Verifier(resultatCreation!.MotDePasseTemporaire, utilisateurRecuParB.MotDePasseHash));

        // Version est une propriété publique ordinaire (absente de
        // HorodatageChampsInterceptor.ProprietesIgnorees) : elle est donc
        // horodatée à la création, transportée dans les champs de l'Outbox et
        // reposée par réflexion à l'arrivée. On le vérifie de bout en bout
        // plutôt que de le supposer.
        Assert.Equal(1, utilisateurRecuParB.Version);

        // DateCreation, elle, est EXCLUE du suivi : elle ne traverse jamais le
        // réseau. C'est CreerEtAppliquer qui doit la tamponner, sinon l'entité
        // reçue resterait à DateTime.MinValue.
        Assert.NotEqual(default, utilisateurRecuParB.DateCreation);

        var repoRolesB = new LocalUtilisateurRoleRepository(contexteB);
        var rolesRecus = await repoRolesB.ObtenirParUtilisateurAsync(resultatCreation!.Id, TestContext.Current.CancellationToken);
        Assert.NotEmpty(rolesRecus);

        await contexteB.DisposeAsync();
        File.Delete(cheminB);
    }

    [Fact]
    public async Task Un_utilisateur_amorce_cote_serveur_arrive_sur_un_appareil_apres_synchro()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var appareilId = Guid.NewGuid();
        var contexte = CreerBaseLocale(out var chemin);
        var moteur = new MoteurSynchronisation(contexte);

        await moteur.SynchroniserAsync(appareilId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var utilisateurRecu = await contexte.Utilisateurs.FirstOrDefaultAsync(
            u => u.NomUtilisateur == $"admin.{suffixe}", TestContext.Current.CancellationToken);
        Assert.NotNull(utilisateurRecu);

        var repoRoles = new LocalUtilisateurRoleRepository(contexte);
        var rolesRecus = await repoRoles.ObtenirParUtilisateurAsync(utilisateurRecu!.Id, TestContext.Current.CancellationToken);
        Assert.NotEmpty(rolesRecus);

        await contexte.DisposeAsync();
        File.Delete(chemin);
    }

    [Fact]
    public async Task Un_statut_eleve_personnalise_cree_hors_ligne_arrive_sur_un_2e_appareil()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var statut = new GenieSoft.Domain.Entities.StatutEleve($"PERSO-{suffixe}", "Statut personnalisé", systeme: false, etablissementId);
        var statutIdCreeParA = statut.Id;
        contexteA.StatutsEleves.Add(statut);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var statutRecuParB = await contexteB.StatutsEleves.FirstOrDefaultAsync(
            s => s.Id == statutIdCreeParA, TestContext.Current.CancellationToken);
        Assert.NotNull(statutRecuParB);
        Assert.Equal($"PERSO-{suffixe}", statutRecuParB!.Code);
        Assert.Equal(etablissementId, statutRecuParB.EtablissementId);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    /// <summary>Table écrite par le serveur seul (DroitsPoussee.TablesJamaisEcritesParUnPoste, 4997dda) : la poussée d'un poste est refusée et rien n'arrive au 2e poste.</summary>
    [Fact]
    public async Task Un_motif_absence_cree_par_un_poste_est_refuse_et_n_arrive_pas_sur_un_2e_appareil()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var motif = new GenieSoft.Domain.Entities.MotifAbsence($"PERSO-{suffixe}", "Motif personnalisé", systeme: false, etablissementId);
        var motifIdCreeParA = motif.Id;
        contexteA.MotifsAbsence.Add(motif);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(0, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var motifRecuParB = await contexteB.MotifsAbsence.FirstOrDefaultAsync(
            m => m.Id == motifIdCreeParA, TestContext.Current.CancellationToken);
        Assert.Null(motifRecuParB);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    /// <summary>Table écrite par le serveur seul (DroitsPoussee.TablesJamaisEcritesParUnPoste, 4997dda) : la poussée d'un poste est refusée et rien n'arrive au 2e poste.</summary>
    [Fact]
    public async Task Un_bareme_notation_cree_par_un_poste_est_refuse_et_n_arrive_pas_sur_un_2e_appareil()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var bareme = new GenieSoft.Domain.Entities.BaremeNotation(
            noteMaximale: 10m, systeme: false, etablissementId, regleArrondi: $"PERSO-{suffixe}");
        var baremeIdCreeParA = bareme.Id;
        contexteA.BaremesNotation.Add(bareme);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(0, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var baremeRecuParB = await contexteB.BaremesNotation.FirstOrDefaultAsync(
            b => b.Id == baremeIdCreeParA, TestContext.Current.CancellationToken);
        Assert.Null(baremeRecuParB);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    [Fact]
    public async Task Un_type_frais_personnalise_cree_hors_ligne_arrive_sur_un_2e_appareil()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var typeFrais = new GenieSoft.Domain.Entities.TypeFrais(
            "Frais personnalisé", $"PERSO-{suffixe}", obligatoire: false, recurrent: false, montantDefaut: null, systeme: false, etablissementId);
        var typeFraisIdCreeParA = typeFrais.Id;
        contexteA.TypesFrais.Add(typeFrais);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var typeFraisRecuParB = await contexteB.TypesFrais.FirstOrDefaultAsync(
            t => t.Id == typeFraisIdCreeParA, TestContext.Current.CancellationToken);
        Assert.NotNull(typeFraisRecuParB);
        Assert.Equal($"PERSO-{suffixe}", typeFraisRecuParB!.Code);
        Assert.Equal(etablissementId, typeFraisRecuParB.EtablissementId);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    [Fact]
    public async Task Un_gabarit_bulletin_personnalise_cree_hors_ligne_arrive_sur_un_2e_appareil()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var gabarit = new GenieSoft.Domain.Entities.GabaritBulletin(
            $"Gabarit {suffixe}", null, null, null,
            parDefaut: false, systeme: false, etablissementId, validationAvantPublication: false);
        var gabaritIdCreeParA = gabarit.Id;
        contexteA.GabaritsBulletin.Add(gabarit);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var gabaritRecuParB = await contexteB.GabaritsBulletin.FirstOrDefaultAsync(
            g => g.Id == gabaritIdCreeParA, TestContext.Current.CancellationToken);
        Assert.NotNull(gabaritRecuParB);
        Assert.Equal($"Gabarit {suffixe}", gabaritRecuParB!.Nom);
        Assert.Equal(etablissementId, gabaritRecuParB.EtablissementId);

        // Le gabarit système pré-semé doit être présent identiquement sur
        // les deux appareils, sans être passé par la synchro.
        var gabaritSystemeSurB = await contexteB.GabaritsBulletin.SingleOrDefaultAsync(
            g => g.Id == GabaritBulletinConfiguration.IdGabaritSystemeParDefaut, TestContext.Current.CancellationToken);
        Assert.NotNull(gabaritSystemeSurB);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    /// <summary>Depuis le correctif C1 résiduel du 2026-10-13, la table "appareil" est gérée
    /// exclusivement par le serveur : un appareil ne se crée plus par la synchro générique
    /// (push), seulement par l'endpoint dédié POST /api/appareils (ou /licence) —
    /// PousserChangementsHandlerTests.TraiterChangementAsync_creation_appareil_est_rejetee_integralement
    /// couvre ce rejet. Cette preuve bout-en-bout vérifie donc la moitié qui reste vraie :
    /// un appareil créé via l'endpoint dédié arrive bien, par simple PULL, sur un 2e appareil
    /// qui ne l'a jamais vu — remplace l'ancienne version (qui créait l'appareil localement
    /// puis le poussait, un chemin désormais rejeté et donc plus jamais atteint).</summary>
    [Fact]
    public async Task Un_appareil_cree_par_l_endpoint_dedie_arrive_sur_un_2e_appareil_apres_synchro()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var appareilCreeId = Guid.NewGuid();
        var reponseCreation = await client.PostAsJsonAsync("/api/appareils",
            new CreerAppareilRequeteApi(appareilCreeId, $"Tablette {suffixe}", "Android"), TestContext.Current.CancellationToken);
        reponseCreation.EnsureSuccessStatusCode();

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var appareilRecuParB = await contexteB.Appareils.FirstOrDefaultAsync(
            a => a.Id == appareilCreeId, TestContext.Current.CancellationToken);
        Assert.NotNull(appareilRecuParB);
        Assert.Equal($"Tablette {suffixe}", appareilRecuParB!.NomAppareil);
        Assert.Equal(etablissementId, appareilRecuParB.EtablissementId);

        await contexteB.DisposeAsync();
        File.Delete(cheminB);
    }

    [Fact]
    public async Task Un_eleve_cree_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseStatut = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"ACTIF-{suffixe}", "Actif"), TestContext.Current.CancellationToken);
        reponseStatut.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatut.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositoryA = new LocalEleveRepository(contexteA);
        var eleve = new GenieSoft.Domain.Entities.Eleve(etablissementId, $"NE-{suffixe}", "Test", "OfflineFirst", new DateTime(2012, 1, 1), statutEleveId);
        var eleveIdCreeParA = eleve.Id;
        repositoryA.Ajouter(eleve);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryB = new LocalEleveRepository(contexteB);
        var elevesRecusParB = await repositoryB.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
        var eleveRecu = Assert.Single(elevesRecusParB);
        Assert.Equal(eleveIdCreeParA, eleveRecu.Id);
        Assert.Equal("Test", eleveRecu.Prenom);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    [Fact]
    public async Task Une_matiere_creee_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositoryA = new LocalMatiereRepository(contexteA);
        var matiere = new GenieSoft.Domain.Entities.Matiere(etablissementId, $"Histoire-{suffixe}", $"HIST-{suffixe}");
        var matiereIdCreeParA = matiere.Id;
        repositoryA.Ajouter(matiere);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryB = new LocalMatiereRepository(contexteB);
        var matieresRecuesParB = await repositoryB.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
        var matiereRecue = Assert.Single(matieresRecuesParB);
        Assert.Equal(matiereIdCreeParA, matiereRecue.Id);
        Assert.Equal($"Histoire-{suffixe}", matiereRecue.Nom);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    /// <summary>Depuis le correctif sécurité du 2026-10-17, "utilisateur" est rejeté
    /// intégralement au push (même raisonnement que "appareil") : contrairement à ses
    /// voisins de cette famille de tests (Élève, Matière, Enseignant…), un utilisateur
    /// ne se crée plus via LocalUtilisateurRepository + push, seulement via l'endpoint
    /// dédié POST /api/utilisateurs. Vérifie la lecture par LocalUtilisateurRepository
    /// (plutôt que directement par le DbContext, comme le test "endpoint dédié"
    /// ci-dessus) après un simple PULL.</summary>
    [Fact]
    public async Task Un_utilisateur_cree_par_l_endpoint_dedie_reste_lisible_par_le_repository_sur_un_2e_appareil()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseCreation = await client.PostAsJsonAsync("/api/utilisateurs",
            new CreerUtilisateurRequeteApi($"utilisateur-{suffixe}", "Test Utilisateur", RoleConfiguration.IdRoleAdministrateur),
            TestContext.Current.CancellationToken);
        reponseCreation.EnsureSuccessStatusCode();
        var resultatCreation = await reponseCreation.Content.ReadFromJsonAsync<CreerUtilisateurResult>(TestContext.Current.CancellationToken);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryB = new LocalUtilisateurRepository(contexteB);
        var utilisateursRecusParB = await repositoryB.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
        var utilisateurRecu = Assert.Single(utilisateursRecusParB, u => u.Id == resultatCreation!.Id);
        Assert.Equal($"utilisateur-{suffixe}", utilisateurRecu.NomUtilisateur);

        await contexteB.DisposeAsync();
        File.Delete(cheminB);
    }

    [Fact]
    public async Task Un_enseignant_cree_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseStatut = await client.PostAsJsonAsync("/api/statuts-enseignants", new CreerStatutEnseignantRequeteApi($"TITULAIRE-{suffixe}", "Titulaire"), TestContext.Current.CancellationToken);
        reponseStatut.EnsureSuccessStatusCode();
        var statutEnseignantId = await reponseStatut.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositoryA = new LocalEnseignantRepository(contexteA);
        var enseignant = new GenieSoft.Domain.Entities.Enseignant(etablissementId, "Test", $"Enseignant-{suffixe}", statutEnseignantId);
        var enseignantIdCreeParA = enseignant.Id;
        repositoryA.Ajouter(enseignant);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryB = new LocalEnseignantRepository(contexteB);
        var enseignantsRecusParB = await repositoryB.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
        var enseignantRecu = Assert.Single(enseignantsRecusParB);
        Assert.Equal(enseignantIdCreeParA, enseignantRecu.Id);
        Assert.Equal($"Enseignant-{suffixe}", enseignantRecu.Nom);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    [Fact]
    public async Task Une_classe_creee_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseNiveau = await client.PostAsJsonAsync("/api/niveaux-classes", new CreerNiveauClasseRequeteApi($"Niveau-{suffixe}", Cycle.College), TestContext.Current.CancellationToken);
        reponseNiveau.EnsureSuccessStatusCode();
        var niveauClasseId = await reponseNiveau.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseAnnee = await client.PostAsJsonAsync("/api/annees-scolaires", new CreerAnneeScolaireRequeteApi($"Annee-{suffixe}", new DateTime(2025, 9, 1), new DateTime(2026, 6, 30)), TestContext.Current.CancellationToken);
        reponseAnnee.EnsureSuccessStatusCode();
        var anneeScolaireId = await reponseAnnee.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositoryA = new LocalClasseRepository(contexteA);
        var classe = new GenieSoft.Domain.Entities.Classe(etablissementId, $"6A-{suffixe}", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General);
        var classeIdCreeParA = classe.Id;
        repositoryA.Ajouter(classe);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryB = new LocalClasseRepository(contexteB);
        var classesRecuesParB = await repositoryB.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
        var classeRecue = Assert.Single(classesRecuesParB);
        Assert.Equal(classeIdCreeParA, classeRecue.Id);
        Assert.Equal($"6A-{suffixe}", classeRecue.Nom);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    [Fact]
    public async Task Une_inscription_creee_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseStatutEleve = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"ACTIF-{suffixe}", "Actif"), TestContext.Current.CancellationToken);
        reponseStatutEleve.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatutEleve.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi($"NE-{suffixe}", "Test", "Inscription", new DateTime(2012, 1, 1), statutEleveId, null), TestContext.Current.CancellationToken);
        reponseEleve.EnsureSuccessStatusCode();
        var eleveId = await reponseEleve.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseNiveau = await client.PostAsJsonAsync("/api/niveaux-classes", new CreerNiveauClasseRequeteApi($"Niveau-{suffixe}", Cycle.College), TestContext.Current.CancellationToken);
        reponseNiveau.EnsureSuccessStatusCode();
        var niveauClasseId = await reponseNiveau.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseAnnee = await client.PostAsJsonAsync("/api/annees-scolaires", new CreerAnneeScolaireRequeteApi($"Annee-{suffixe}", new DateTime(2025, 9, 1), new DateTime(2026, 6, 30)), TestContext.Current.CancellationToken);
        reponseAnnee.EnsureSuccessStatusCode();
        var anneeScolaireId = await reponseAnnee.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseClasse = await client.PostAsJsonAsync("/api/classes", new CreerClasseRequeteApi($"6A-{suffixe}", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General, null, null, null), TestContext.Current.CancellationToken);
        reponseClasse.EnsureSuccessStatusCode();
        var classeId = await reponseClasse.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositoryA = new LocalInscriptionRepository(contexteA);
        var inscription = new GenieSoft.Domain.Entities.Inscription(etablissementId, eleveId, anneeScolaireId, classeId, TypeInscription.Nouvelle);
        var inscriptionIdCreeParA = inscription.Id;
        repositoryA.Ajouter(inscription);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryB = new LocalInscriptionRepository(contexteB);
        var inscriptionsRecuesParB = await repositoryB.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
        var inscriptionRecue = Assert.Single(inscriptionsRecuesParB);
        Assert.Equal(inscriptionIdCreeParA, inscriptionRecue.Id);
        Assert.Equal(eleveId, inscriptionRecue.EleveId);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    [Fact]
    public async Task Une_presence_creee_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseStatutEleve = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"ACTIF-{suffixe}", "Actif"), TestContext.Current.CancellationToken);
        reponseStatutEleve.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatutEleve.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi($"NE-{suffixe}", "Test", "Presence", new DateTime(2012, 1, 1), statutEleveId, null), TestContext.Current.CancellationToken);
        reponseEleve.EnsureSuccessStatusCode();
        var eleveId = await reponseEleve.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseNiveau = await client.PostAsJsonAsync("/api/niveaux-classes", new CreerNiveauClasseRequeteApi($"Niveau-{suffixe}", Cycle.College), TestContext.Current.CancellationToken);
        reponseNiveau.EnsureSuccessStatusCode();
        var niveauClasseId = await reponseNiveau.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseAnnee = await client.PostAsJsonAsync("/api/annees-scolaires", new CreerAnneeScolaireRequeteApi($"Annee-{suffixe}", new DateTime(2025, 9, 1), new DateTime(2026, 6, 30)), TestContext.Current.CancellationToken);
        reponseAnnee.EnsureSuccessStatusCode();
        var anneeScolaireId = await reponseAnnee.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseClasse = await client.PostAsJsonAsync("/api/classes", new CreerClasseRequeteApi($"6A-{suffixe}", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General, null, null, null), TestContext.Current.CancellationToken);
        reponseClasse.EnsureSuccessStatusCode();
        var classeId = await reponseClasse.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositoryA = new LocalPresenceRepository(contexteA);
        var presence = new GenieSoft.Domain.Entities.Presence(etablissementId, eleveId, classeId, DateTime.UtcNow.Date, StatutPresence.Absent);
        var presenceIdCreeParA = presence.Id;
        repositoryA.Ajouter(presence);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryB = new LocalPresenceRepository(contexteB);
        var presencesRecuesParB = await repositoryB.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
        var presenceRecue = Assert.Single(presencesRecuesParB);
        Assert.Equal(presenceIdCreeParA, presenceRecue.Id);
        Assert.Equal(StatutPresence.Absent, presenceRecue.Statut);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    [Fact]
    public async Task Une_evaluation_et_sa_note_creees_via_le_repository_local_se_synchronisent_et_restent_lisibles_par_le_repository()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseStatutEleve = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"ACTIF-{suffixe}", "Actif"), TestContext.Current.CancellationToken);
        reponseStatutEleve.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatutEleve.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi($"NE-{suffixe}", "Test", "Notes", new DateTime(2012, 1, 1), statutEleveId, null), TestContext.Current.CancellationToken);
        reponseEleve.EnsureSuccessStatusCode();
        var eleveId = await reponseEleve.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseNiveau = await client.PostAsJsonAsync("/api/niveaux-classes", new CreerNiveauClasseRequeteApi($"Niveau-{suffixe}", Cycle.College), TestContext.Current.CancellationToken);
        reponseNiveau.EnsureSuccessStatusCode();
        var niveauClasseId = await reponseNiveau.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseAnnee = await client.PostAsJsonAsync("/api/annees-scolaires", new CreerAnneeScolaireRequeteApi($"Annee-{suffixe}", new DateTime(2025, 9, 1), new DateTime(2026, 6, 30)), TestContext.Current.CancellationToken);
        reponseAnnee.EnsureSuccessStatusCode();
        var anneeScolaireId = await reponseAnnee.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseClasse = await client.PostAsJsonAsync("/api/classes", new CreerClasseRequeteApi($"6A-{suffixe}", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General, null, null, null), TestContext.Current.CancellationToken);
        reponseClasse.EnsureSuccessStatusCode();
        var classeId = await reponseClasse.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseMatiere = await client.PostAsJsonAsync("/api/matieres", new CreerMatiereRequeteApi($"Matiere-{suffixe}", null), TestContext.Current.CancellationToken);
        reponseMatiere.EnsureSuccessStatusCode();
        var matiereId = await reponseMatiere.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseStatutEnseignant = await client.PostAsJsonAsync("/api/statuts-enseignants", new CreerStatutEnseignantRequeteApi($"TITULAIRE-{suffixe}", "Titulaire"), TestContext.Current.CancellationToken);
        reponseStatutEnseignant.EnsureSuccessStatusCode();
        var statutEnseignantId = await reponseStatutEnseignant.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseEnseignant = await client.PostAsJsonAsync("/api/enseignants", new CreerEnseignantRequeteApi("Test", $"Enseignant-{suffixe}", statutEnseignantId, null, null, null, null, null, MatiereIds: [matiereId]), TestContext.Current.CancellationToken);
        reponseEnseignant.EnsureSuccessStatusCode();
        var enseignantId = await reponseEnseignant.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);
        // Travail 23 : une évaluation ou un créneau exige l'affectation de l'enseignant à cette matière dans la classe.
        (await client.PostAsJsonAsync("/api/affectations-enseignants", new CreerAffectationEnseignantRequeteApi(enseignantId, classeId, matiereId, anneeScolaireId, null, null, false), TestContext.Current.CancellationToken)).EnsureSuccessStatusCode();

        var reponsePeriode = await client.PostAsJsonAsync("/api/periodes-notation", new CreerPeriodeNotationRequeteApi(anneeScolaireId, $"Periode-{suffixe}", new DateTime(2025, 9, 1), new DateTime(2025, 12, 20)), TestContext.Current.CancellationToken);
        reponsePeriode.EnsureSuccessStatusCode();
        var periodeId = await reponsePeriode.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseType = await client.PostAsJsonAsync("/api/types-evaluation", new CreerTypeEvaluationRequeteApi($"DEVOIR-{suffixe}", "Devoir"), TestContext.Current.CancellationToken);
        reponseType.EnsureSuccessStatusCode();
        var typeEvaluationId = await reponseType.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositoryEvaluationA = new LocalEvaluationRepository(contexteA);
        var evaluation = new GenieSoft.Domain.Entities.Evaluation(
            etablissementId, periodeId, classeId, matiereId, enseignantId, typeEvaluationId,
            $"Evaluation-{suffixe}", new DateTime(2025, 10, 15), noteMaximale: 20m, coefficient: 1m);
        var evaluationIdCreeParA = evaluation.Id;
        repositoryEvaluationA.Ajouter(evaluation);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var repositoryNoteA = new LocalNoteRepository(contexteA);
        var note = new GenieSoft.Domain.Entities.Note(etablissementId, evaluationIdCreeParA, eleveId, valeur: 15.5m);
        var noteIdCreeParA = note.Id;
        repositoryNoteA.Ajouter(note);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(2, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryEvaluationB = new LocalEvaluationRepository(contexteB);
        var evaluationsRecuesParB = await repositoryEvaluationB.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
        var evaluationRecue = Assert.Single(evaluationsRecuesParB);
        Assert.Equal(evaluationIdCreeParA, evaluationRecue.Id);

        var repositoryNoteB = new LocalNoteRepository(contexteB);
        var notesRecuesParB = await repositoryNoteB.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
        var noteRecue = Assert.Single(notesRecuesParB);
        Assert.Equal(noteIdCreeParA, noteRecue.Id);
        Assert.Equal(15.5m, noteRecue.Valeur);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    [Fact]
    public async Task Un_paiement_et_son_echeancier_crees_via_le_repository_local_se_synchronisent_et_restent_coherents()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseStatutEleve = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"ACTIF-{suffixe}", "Actif"), TestContext.Current.CancellationToken);
        reponseStatutEleve.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatutEleve.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi($"NE-{suffixe}", "Test", "Finances", new DateTime(2012, 1, 1), statutEleveId, null), TestContext.Current.CancellationToken);
        reponseEleve.EnsureSuccessStatusCode();
        var eleveId = await reponseEleve.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseModePaiement = await client.PostAsJsonAsync("/api/modes-paiement", new CreerModePaiementRequeteApi($"ESPECES-{suffixe}", "Espèces"), TestContext.Current.CancellationToken);
        reponseModePaiement.EnsureSuccessStatusCode();
        var modePaiementId = await reponseModePaiement.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var moteurA = new MoteurSynchronisation(contexteA);

        // TypeFrais/PeriodeFrais n'ont pas d'endpoint Api de création (même situation que TypeFrais plus haut dans ce fichier) : créés directement, synchronisés une première fois pour exister côté serveur avant que l'Echeancier ne les référence.
        var typeFrais = new GenieSoft.Domain.Entities.TypeFrais($"Frais-{suffixe}", $"FRAIS-{suffixe}", obligatoire: true, recurrent: false, montantDefaut: null, systeme: false, etablissementId);
        var periodeFrais = new GenieSoft.Domain.Entities.PeriodeFrais($"PERIODE-{suffixe}", $"Periode {suffixe}", systeme: false, etablissementId);
        contexteA.TypesFrais.Add(typeFrais);
        contexteA.PeriodesFrais.Add(periodeFrais);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var resultatSeed = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(2, resultatSeed.EnvoyesAvecSucces);
        Assert.Equal(0, resultatSeed.Conflits);

        // Échéancier + paiement + reçu + synthèse : même séquence de mutations que ServicePaiementsLocal.CreerPaiementAsync (Task 3), dans la même base locale.
        var repositoryEcheancierA = new LocalEcheancierRepository(contexteA);
        var echeancier = new GenieSoft.Domain.Entities.Echeancier(etablissementId, eleveId, typeFrais.Id, periodeFrais.Id, Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, new DateTime(2025, 12, 1));
        var echeancierIdCreeParA = echeancier.Id;
        repositoryEcheancierA.Ajouter(echeancier);

        var maintenant = DateTime.UtcNow;
        echeancier.AppliquerPaiement(20000m, maintenant);

        var repositoryPaiementA = new LocalPaiementRepository(contexteA);
        var paiement = new GenieSoft.Domain.Entities.Paiement(etablissementId, eleveId, echeancierIdCreeParA, 20000m, maintenant, modePaiementId, "TXN-TEST", enregistrePar: null);
        var paiementIdCreeParA = paiement.Id;
        repositoryPaiementA.Ajouter(paiement);

        var repositoryRecuA = new LocalRecuRepository(contexteA);
        var recu = new GenieSoft.Domain.Entities.Recu(etablissementId, $"REC-{suffixe}", eleveId, paiementIdCreeParA, 20000m, null, maintenant, null);
        var recuIdCreeParA = recu.Id;
        repositoryRecuA.Ajouter(recu);
        paiement.LierRecu(recuIdCreeParA, maintenant);

        var repositorySyntheseA = new LocalSyntheseFinanciereEleveRepository(contexteA);
        repositorySyntheseA.Ajouter(new GenieSoft.Domain.Entities.SyntheseFinanciereEleve(
            etablissementId, eleveId, totalDu: 50000m, totalPaye: 20000m, soldeRestant: 30000m, GenieSoft.Domain.Enums.StatutPaiementEleve.Partiel));

        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var resultatPaiement = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(4, resultatPaiement.EnvoyesAvecSucces);
        Assert.Equal(0, resultatPaiement.Conflits);

        // Appareil B : synchronise, doit recevoir les 4 entités et les retrouver cohérentes entre elles.
        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryEcheancierB = new LocalEcheancierRepository(contexteB);
        var echeancierRecu = await repositoryEcheancierB.ObtenirParIdAsync(echeancierIdCreeParA, etablissementId, TestContext.Current.CancellationToken);
        Assert.NotNull(echeancierRecu);
        Assert.Equal(20000m, echeancierRecu!.MontantPaye);
        Assert.Equal(30000m, echeancierRecu.Solde);
        Assert.Equal(GenieSoft.Domain.Enums.StatutEcheancier.Actif, echeancierRecu.Statut);

        var repositoryPaiementB = new LocalPaiementRepository(contexteB);
        var paiementsRecusParB = await repositoryPaiementB.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
        var paiementRecu = Assert.Single(paiementsRecusParB);
        Assert.Equal(paiementIdCreeParA, paiementRecu.Id);
        Assert.Equal(recuIdCreeParA, paiementRecu.RecuId);

        var repositoryRecuB = new LocalRecuRepository(contexteB);
        var recusRecusParB = await repositoryRecuB.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
        var recuRecu = Assert.Single(recusRecusParB);
        Assert.Equal($"REC-{suffixe}", recuRecu.NumeroRecu);

        var repositorySyntheseB = new LocalSyntheseFinanciereEleveRepository(contexteB);
        var synthesesRecuesParB = await repositorySyntheseB.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
        var syntheseRecue = Assert.Single(synthesesRecuesParB);
        Assert.Equal(30000m, syntheseRecue.SoldeRestant);
        Assert.Equal(GenieSoft.Domain.Enums.StatutPaiementEleve.Partiel, syntheseRecue.StatutPaiement);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    [Fact]
    public async Task Un_recu_en_double_est_mis_en_quarantaine_sans_bloquer_le_reste_de_l_appareil()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseStatut = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"ACTIF-{suffixe}", "Actif"), TestContext.Current.CancellationToken);
        reponseStatut.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatut.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi($"NE-{suffixe}", "Test", "Doublon", new DateTime(2012, 1, 1), statutEleveId, null), TestContext.Current.CancellationToken);
        reponseEleve.EnsureSuccessStatusCode();
        var eleveId = await reponseEleve.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var numeroRecu = $"REC-{suffixe}";
        var maintenant = DateTime.UtcNow;

        // Appareil A : un reçu, il passe.
        var contexteA = CreerBaseLocale(out var cheminA);
        var recuA = new GenieSoft.Domain.Entities.Recu(etablissementId, numeroRecu, eleveId, null, 1000m, null, maintenant, null);
        contexteA.Recus.Add(recuA);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);
        var resultatA = await new MoteurSynchronisation(contexteA).SynchroniserAsync(Guid.NewGuid(), client, 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Rejetes);

        // Appareil B : même numéro de reçu (index unique serveur) + un élève créé sur B.
        var contexteB = CreerBaseLocale(out var cheminB);
        var recuB = new GenieSoft.Domain.Entities.Recu(etablissementId, numeroRecu, eleveId, null, 2000m, null, maintenant.AddSeconds(1), null);
        var eleveB = new GenieSoft.Domain.Entities.Eleve(etablissementId, $"NE-B-{suffixe}", "Eleve", "DeB", new DateTime(2012, 1, 1), statutEleveId);
        contexteB.Recus.Add(recuB);
        contexteB.Eleves.Add(eleveB);
        await contexteB.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurB = new MoteurSynchronisation(contexteB);
        var appareilBId = Guid.NewGuid();
        var resultatB = await moteurB.SynchroniserAsync(appareilBId, client, 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatB.Rejetes);
        // l'élève de B est parti vers le serveur malgré le reçu rejeté
        var lignesEleveB = await contexteB.ChangementsSortants.AsNoTracking()
            .Where(c => c.EnregistrementId == eleveB.Id).ToListAsync(TestContext.Current.CancellationToken);
        Assert.NotEmpty(lignesEleveB);
        Assert.All(lignesEleveB, l => Assert.True(l.EstEnvoye));

        await moteurB.SynchroniserAsync(appareilBId, client, 0, TestContext.Current.CancellationToken);
        await moteurB.SynchroniserAsync(appareilBId, client, 0, TestContext.Current.CancellationToken);

        var ligneRecuB = await contexteB.ChangementsSortants.AsNoTracking()
            .SingleAsync(c => c.EnregistrementId == recuB.Id, TestContext.Current.CancellationToken);
        Assert.True(ligneRecuB.EnQuarantaine, $"tentatives={ligneRecuB.NbTentatives} envoye={ligneRecuB.EstEnvoye} erreur={ligneRecuB.DerniereErreur}");
        Assert.Equal(3, ligneRecuB.NbTentatives);

        // Appareil C : reçoit l'élève de B et le reçu de A.
        var contexteC = CreerBaseLocale(out var cheminC);
        await new MoteurSynchronisation(contexteC).SynchroniserAsync(Guid.NewGuid(), client, 0, TestContext.Current.CancellationToken);
        Assert.NotNull(await contexteC.Eleves.AsNoTracking().FirstOrDefaultAsync(e => e.Id == eleveB.Id, TestContext.Current.CancellationToken));
        Assert.NotNull(await contexteC.Recus.AsNoTracking().FirstOrDefaultAsync(r => r.Id == recuA.Id, TestContext.Current.CancellationToken));
        Assert.Null(await contexteC.Recus.AsNoTracking().FirstOrDefaultAsync(r => r.Id == recuB.Id, TestContext.Current.CancellationToken));

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        await contexteC.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
        File.Delete(cheminC);
    }

    [Fact]
    public async Task Un_document_genere_cree_via_le_repository_local_se_synchronise_et_reste_lisible_par_le_repository()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseStatut = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"ACTIF-{suffixe}", "Actif"), TestContext.Current.CancellationToken);
        reponseStatut.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatut.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi($"NE-{suffixe}", "Test", "Document", new DateTime(2012, 1, 1), statutEleveId, null), TestContext.Current.CancellationToken);
        reponseEleve.EnsureSuccessStatusCode();
        var eleveId = await reponseEleve.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositoryA = new LocalDocumentGenereRepository(contexteA);
        var document = new GenieSoft.Domain.Entities.DocumentGenere(etablissementId, eleveId, "BULLETIN");
        var documentIdCreeParA = document.Id;
        var documentTypeDocumentCreeParA = document.TypeDocument;
        repositoryA.Ajouter(document);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryB = new LocalDocumentGenereRepository(contexteB);
        var documentsRecusParB = await repositoryB.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
        var documentRecu = Assert.Single(documentsRecusParB);
        Assert.Equal(documentIdCreeParA, documentRecu.Id);
        Assert.Equal(eleveId, documentRecu.EleveId);
        Assert.Equal(documentTypeDocumentCreeParA, documentRecu.TypeDocument);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    [Fact]
    public async Task Un_creneau_edt_cree_hors_ligne_sur_un_appareil_arrive_sur_un_2e_appareil_apres_synchro()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseNiveau = await client.PostAsJsonAsync("/api/niveaux-classes", new CreerNiveauClasseRequeteApi($"Niveau-{suffixe}", Cycle.College), TestContext.Current.CancellationToken);
        reponseNiveau.EnsureSuccessStatusCode();
        var niveauClasseId = await reponseNiveau.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseAnnee = await client.PostAsJsonAsync("/api/annees-scolaires", new CreerAnneeScolaireRequeteApi($"Annee-{suffixe}", new DateTime(2025, 9, 1), new DateTime(2026, 6, 30)), TestContext.Current.CancellationToken);
        reponseAnnee.EnsureSuccessStatusCode();
        var anneeScolaireId = await reponseAnnee.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseClasse = await client.PostAsJsonAsync("/api/classes", new CreerClasseRequeteApi($"6A-{suffixe}", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General, null, null, null), TestContext.Current.CancellationToken);
        reponseClasse.EnsureSuccessStatusCode();
        var classeId = await reponseClasse.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseMatiere = await client.PostAsJsonAsync("/api/matieres", new CreerMatiereRequeteApi($"Matiere-{suffixe}", null), TestContext.Current.CancellationToken);
        reponseMatiere.EnsureSuccessStatusCode();
        var matiereId = await reponseMatiere.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseStatutEnseignant = await client.PostAsJsonAsync("/api/statuts-enseignants", new CreerStatutEnseignantRequeteApi($"TITULAIRE-{suffixe}", "Titulaire"), TestContext.Current.CancellationToken);
        reponseStatutEnseignant.EnsureSuccessStatusCode();
        var statutEnseignantId = await reponseStatutEnseignant.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseEnseignant = await client.PostAsJsonAsync("/api/enseignants", new CreerEnseignantRequeteApi("Test", $"Enseignant-{suffixe}", statutEnseignantId, null, null, null, null, null, MatiereIds: [matiereId]), TestContext.Current.CancellationToken);
        reponseEnseignant.EnsureSuccessStatusCode();
        var enseignantId = await reponseEnseignant.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);
        // Travail 23 : une évaluation ou un créneau exige l'affectation de l'enseignant à cette matière dans la classe.
        (await client.PostAsJsonAsync("/api/affectations-enseignants", new CreerAffectationEnseignantRequeteApi(enseignantId, classeId, matiereId, anneeScolaireId, null, null, false), TestContext.Current.CancellationToken)).EnsureSuccessStatusCode();

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositoryA = new LocalCreneauEdtRepository(contexteA);
        var creneau = new GenieSoft.Domain.Entities.CreneauEdt(
            etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
            jourSemaine: 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), $"Salle-{suffixe}");
        var creneauIdCreeParA = creneau.Id;
        repositoryA.Ajouter(creneau);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryB = new LocalCreneauEdtRepository(contexteB);
        var creneauxRecusParB = await repositoryB.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
        var creneauRecu = Assert.Single(creneauxRecusParB);
        Assert.Equal(creneauIdCreeParA, creneauRecu.Id);
        Assert.Equal(classeId, creneauRecu.ClasseId);
        Assert.Equal(matiereId, creneauRecu.MatiereId);
        Assert.Equal(enseignantId, creneauRecu.EnseignantId);
        Assert.Equal(1, creneauRecu.JourSemaine);
        Assert.Equal(TimeSpan.FromHours(8), creneauRecu.HeureDebut);
        Assert.Equal(TimeSpan.FromHours(9), creneauRecu.HeureFin);
        Assert.Equal($"Salle-{suffixe}", creneauRecu.Salle);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    [Fact]
    public async Task Un_stage_cree_hors_ligne_sur_un_appareil_arrive_sur_un_2e_appareil_apres_synchro()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseNiveau = await client.PostAsJsonAsync("/api/niveaux-classes", new CreerNiveauClasseRequeteApi($"Niveau-{suffixe}", Cycle.College), TestContext.Current.CancellationToken);
        reponseNiveau.EnsureSuccessStatusCode();
        var niveauClasseId = await reponseNiveau.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseAnnee = await client.PostAsJsonAsync("/api/annees-scolaires", new CreerAnneeScolaireRequeteApi($"Annee-{suffixe}", new DateTime(2025, 9, 1), new DateTime(2026, 6, 30)), TestContext.Current.CancellationToken);
        reponseAnnee.EnsureSuccessStatusCode();
        var anneeScolaireId = await reponseAnnee.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseClasse = await client.PostAsJsonAsync("/api/classes", new CreerClasseRequeteApi($"3PRO-{suffixe}", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.Professionnel, null, null, null), TestContext.Current.CancellationToken);
        reponseClasse.EnsureSuccessStatusCode();
        var classeId = await reponseClasse.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseStatutEleve = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"ACTIF-{suffixe}", "Actif"), TestContext.Current.CancellationToken);
        reponseStatutEleve.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatutEleve.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi($"NE-STAGE-{suffixe}", "Test", $"Eleve-{suffixe}", new DateTime(2007, 1, 1), statutEleveId, null), TestContext.Current.CancellationToken);
        reponseEleve.EnsureSuccessStatusCode();
        var eleveId = await reponseEleve.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseStatutEnseignant = await client.PostAsJsonAsync("/api/statuts-enseignants", new CreerStatutEnseignantRequeteApi($"TITULAIRE-{suffixe}", "Titulaire"), TestContext.Current.CancellationToken);
        reponseStatutEnseignant.EnsureSuccessStatusCode();
        var statutEnseignantId = await reponseStatutEnseignant.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseEnseignant = await client.PostAsJsonAsync("/api/enseignants", new CreerEnseignantRequeteApi("Test", $"Enseignant-{suffixe}", statutEnseignantId, null, null, null, null, null), TestContext.Current.CancellationToken);
        reponseEnseignant.EnsureSuccessStatusCode();
        var enseignantId = await reponseEnseignant.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositoryA = new LocalStageRepository(contexteA);
        var dateDebut = new DateTime(2025, 9, 1, 8, 0, 0, DateTimeKind.Utc);
        var dateFin = new DateTime(2025, 9, 30, 17, 0, 0, DateTimeKind.Utc);
        var stage = new GenieSoft.Domain.Entities.Stage(
            etablissementId, eleveId, classeId, anneeScolaireId,
            $"Entreprise-{suffixe}", "123 Rue Test", "Développement Web",
            enseignantId, "Jean Dupont", "01234567890", "jean@test.com",
            dateDebut, dateFin, noteSur: 20);
        var stageIdCreeParA = stage.Id;
        repositoryA.Ajouter(stage);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryB = new LocalStageRepository(contexteB);
        var stagesRecusParB = await repositoryB.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
        var stageRecu = Assert.Single(stagesRecusParB);
        Assert.Equal(stageIdCreeParA, stageRecu.Id);
        Assert.Equal(eleveId, stageRecu.EleveId);
        Assert.Equal(classeId, stageRecu.ClasseId);
        Assert.Equal(anneeScolaireId, stageRecu.AnneeScolaireId);
        Assert.Equal($"Entreprise-{suffixe}", stageRecu.NomEntreprise);
        Assert.Equal("123 Rue Test", stageRecu.AdresseEntreprise);
        Assert.Equal("Développement Web", stageRecu.ThemeStage);
        Assert.Equal(enseignantId, stageRecu.EnseignantTuteurId);
        Assert.Equal("Jean Dupont", stageRecu.NomMaitreStage);
        Assert.Equal("01234567890", stageRecu.TelephoneMaitreStage);
        Assert.Equal("jean@test.com", stageRecu.EmailMaitreStage);
        Assert.Equal(dateDebut, stageRecu.DateDebut);
        Assert.Equal(dateFin, stageRecu.DateFin);
        Assert.Equal(20m, stageRecu.NoteSur);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    [Fact]
    public async Task Un_type_enseignement_actif_cree_hors_ligne_sur_un_appareil_arrive_sur_un_2e_appareil_apres_synchro()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositoryA = new LocalEtablissementTypeEnseignementActifRepository(contexteA);
        var dateActivation = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var typeActif = new GenieSoft.Domain.Entities.EtablissementTypeEnseignementActif(etablissementId, TypeEnseignement.Professionnel, dateActivation);
        var typeActifIdCreeParA = typeActif.Id;
        repositoryA.Ajouter(typeActif);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryB = new LocalEtablissementTypeEnseignementActifRepository(contexteB);
        var typesRecusParB = await repositoryB.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
        var typeRecu = Assert.Single(typesRecusParB);
        Assert.Equal(typeActifIdCreeParA, typeRecu.Id);
        Assert.Equal(TypeEnseignement.Professionnel, typeRecu.TypeEnseignement);
        Assert.Equal(dateActivation, typeRecu.DateActivation);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    [Fact]
    public async Task Une_grille_tarifaire_creee_hors_ligne_sur_un_appareil_arrive_sur_un_2e_appareil_apres_synchro()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseTypeFrais = await client.PostAsJsonAsync("/api/types-frais", new CreerTypeFraisRequeteApi($"Scolarite-{suffixe}", $"SCOL-{suffixe}", true, true, null), TestContext.Current.CancellationToken);
        reponseTypeFrais.EnsureSuccessStatusCode();
        var typeFraisId = await reponseTypeFrais.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponsePeriodeFrais = await client.PostAsJsonAsync("/api/periodes-frais", new CreerPeriodeFraisRequeteApi($"T1-{suffixe}", $"Trimestre 1 {suffixe}"), TestContext.Current.CancellationToken);
        reponsePeriodeFrais.EnsureSuccessStatusCode();
        var periodeFraisId = await reponsePeriodeFrais.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositoryA = new LocalGrilleTarifaireRepository(contexteA);
        var grille = new GenieSoft.Domain.Entities.GrilleTarifaire(
            etablissementId, typeFraisId, periodeFraisId, Secteur.Public, TypeEnseignement.General, 15000m);
        var grilleIdCreeParA = grille.Id;
        repositoryA.Ajouter(grille);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryB = new LocalGrilleTarifaireRepository(contexteB);
        var grillesRecuesParB = await repositoryB.ObtenirToutesAsync(etablissementId, TestContext.Current.CancellationToken);
        var grilleRecue = Assert.Single(grillesRecuesParB);
        Assert.Equal(grilleIdCreeParA, grilleRecue.Id);
        Assert.Equal(typeFraisId, grilleRecue.TypeFraisId);
        Assert.Equal(periodeFraisId, grilleRecue.PeriodeFraisId);
        Assert.Equal(Secteur.Public, grilleRecue.Secteur);
        Assert.Equal(TypeEnseignement.General, grilleRecue.TypeEnseignement);
        Assert.Equal(15000m, grilleRecue.Montant);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    /// <summary>Preuve de synchro bout-en-bout pour Etablissement — cas particulier du
    /// registre (Tâche 7) : contrairement à toutes les autres entités ci-dessus,
    /// Etablissement n'est JAMAIS créé par un repository local, il naît côté serveur à
    /// l'amorçage (POST api/amorcage/etablissement, voir ObtenirClientAuthentifieAsync).
    /// Le test part donc de cet établissement déjà existant côté serveur, le fait
    /// d'abord descendre en local sur l'appareil A par une première synchro, le modifie
    /// SEULEMENT ENSUITE via LocalEtablissementRepository (jamais Ajouter, qui créerait
    /// un doublon en base serveur), synchronise à nouveau pour pousser la modification,
    /// puis vérifie qu'elle arrive sur l'appareil B après sa propre synchro.</summary>
    [Fact]
    public async Task Un_etablissement_modifie_sur_un_appareil_arrive_sur_un_2e_appareil_apres_synchro()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        // Appareil A : première synchro — fait descendre l'établissement créé à
        // l'amorçage (aucune création locale, rien à pousser).
        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var moteurA = new MoteurSynchronisation(contexteA);
        await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryA = new LocalEtablissementRepository(contexteA);
        var etablissementRecuParA = await repositoryA.ObtenirParIdAsync(etablissementId, TestContext.Current.CancellationToken);
        Assert.NotNull(etablissementRecuParA);

        // Modification locale APRÈS la première synchro, puis 2e synchro pour la pousser.
        etablissementRecuParA!.ModifierIdentite(
            $"École Modifiée {suffixe}", "Niamey", "Niamey", "90000000", "contact@ecole.test",
            null, "Le Directeur", "Directeur", null, DateTime.UtcNow);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(1, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        // Appareil B : synchronise, doit recevoir la modification poussée par A.
        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositoryB = new LocalEtablissementRepository(contexteB);
        var etablissementRecuParB = await repositoryB.ObtenirParIdAsync(etablissementId, TestContext.Current.CancellationToken);
        Assert.NotNull(etablissementRecuParB);
        Assert.Equal($"École Modifiée {suffixe}", etablissementRecuParB!.Nom);
        Assert.Equal("Niamey", etablissementRecuParB.Ville);
        Assert.Equal("contact@ecole.test", etablissementRecuParB.Email);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    /// <summary>Preuve de synchro bout-en-bout pour SessionExamen + CandidatExamen (Tâche 8,
    /// relation maître-détail comme Paiement/Recu) : les deux entités sont créées ensemble hors
    /// ligne sur l'appareil A (une session et 2 candidats), puis doivent arriver cohérentes — les
    /// candidats liés à la BONNE session par SessionExamenId — sur l'appareil B après synchro.</summary>
    [Fact]
    public async Task Une_session_d_examen_et_ses_candidats_crees_hors_ligne_sur_un_appareil_arrivent_sur_un_2e_appareil_apres_synchro()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseStatutEleve = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"ACTIF-{suffixe}", "Actif"), TestContext.Current.CancellationToken);
        reponseStatutEleve.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatutEleve.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseEleve1 = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi($"NE-EX1-{suffixe}", "Candidat", "Un", new DateTime(2009, 1, 1), statutEleveId, null), TestContext.Current.CancellationToken);
        reponseEleve1.EnsureSuccessStatusCode();
        var eleve1Id = await reponseEleve1.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseEleve2 = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi($"NE-EX2-{suffixe}", "Candidat", "Deux", new DateTime(2009, 2, 1), statutEleveId, null), TestContext.Current.CancellationToken);
        reponseEleve2.EnsureSuccessStatusCode();
        var eleve2Id = await reponseEleve2.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseNiveau = await client.PostAsJsonAsync("/api/niveaux-classes", new CreerNiveauClasseRequeteApi($"Niveau-{suffixe}", Cycle.College), TestContext.Current.CancellationToken);
        reponseNiveau.EnsureSuccessStatusCode();
        var niveauClasseId = await reponseNiveau.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseAnnee = await client.PostAsJsonAsync("/api/annees-scolaires", new CreerAnneeScolaireRequeteApi($"Annee-{suffixe}", new DateTime(2025, 9, 1), new DateTime(2026, 6, 30)), TestContext.Current.CancellationToken);
        reponseAnnee.EnsureSuccessStatusCode();
        var anneeScolaireId = await reponseAnnee.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseClasse = await client.PostAsJsonAsync("/api/classes", new CreerClasseRequeteApi($"3A-{suffixe}", niveauClasseId, anneeScolaireId, Cycle.College, TypeEnseignement.General, null, null, null), TestContext.Current.CancellationToken);
        reponseClasse.EnsureSuccessStatusCode();
        var classeId = await reponseClasse.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        // Appareil A : crée la session ET ses 2 candidats hors-ligne, dans la même transaction locale.
        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        var repositorySessionA = new LocalSessionExamenRepository(contexteA);
        var session = new GenieSoft.Domain.Entities.SessionExamen(etablissementId, TypeExamen.Bepc, anneeScolaireId);
        var sessionIdCreeParA = session.Id;
        repositorySessionA.Ajouter(session);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var repositoryCandidatA = new LocalCandidatExamenRepository(contexteA);
        repositoryCandidatA.Ajouter(new GenieSoft.Domain.Entities.CandidatExamen(etablissementId, sessionIdCreeParA, eleve1Id, classeId));
        repositoryCandidatA.Ajouter(new GenieSoft.Domain.Entities.CandidatExamen(etablissementId, sessionIdCreeParA, eleve2Id, classeId));
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(3, resultatA.EnvoyesAvecSucces);
        Assert.Equal(0, resultatA.Conflits);

        // Appareil B : synchronise, doit recevoir la session ET ses 2 candidats, correctement liés.
        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var repositorySessionB = new LocalSessionExamenRepository(contexteB);
        var sessionsRecuesParB = await repositorySessionB.ObtenirTousAsync(etablissementId, TestContext.Current.CancellationToken);
        var sessionRecue = Assert.Single(sessionsRecuesParB);
        Assert.Equal(sessionIdCreeParA, sessionRecue.Id);
        Assert.Equal(TypeExamen.Bepc, sessionRecue.Type);
        Assert.Equal(anneeScolaireId, sessionRecue.AnneeScolaireId);
        Assert.Equal(EtapeSessionExamen.ListeConstituee, sessionRecue.Etape);

        var repositoryCandidatB = new LocalCandidatExamenRepository(contexteB);
        var candidatsRecusParB = await repositoryCandidatB.ObtenirParSessionAsync(sessionRecue.Id, etablissementId, TestContext.Current.CancellationToken);
        Assert.Equal(2, candidatsRecusParB.Count);
        Assert.All(candidatsRecusParB, c => Assert.Equal(sessionRecue.Id, c.SessionExamenId));
        Assert.Contains(candidatsRecusParB, c => c.EleveId == eleve1Id && c.ClasseId == classeId);
        Assert.Contains(candidatsRecusParB, c => c.EleveId == eleve2Id && c.ClasseId == classeId);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    [Fact]
    public async Task Plus_de_500_changements_en_attente_arrivent_en_un_seul_appel_a_SynchroniserAsync()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseStatut = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"ACTIF-{suffixe}", "Actif"), TestContext.Current.CancellationToken);
        reponseStatut.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatut.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        // Appareil A : crée 501 élèves hors-ligne (un de plus que la taille de page
        // serveur, 500), synchronise en un seul appel à SynchroniserAsync.
        const int nombreEleves = 501;
        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);
        for (var i = 0; i < nombreEleves; i++)
        {
            contexteA.Eleves.Add(new GenieSoft.Domain.Entities.Eleve(
                etablissementId, $"NE-PAGE-{suffixe}-{i}", "Test", $"Pagination{i}", new DateTime(2012, 1, 1), statutEleveId));
        }
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultatA = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(nombreEleves, resultatA.EnvoyesAvecSucces);

        // Appareil B : un seul appel à SynchroniserAsync doit recevoir les 501 élèves
        // (plusieurs pages internes de 500, jamais visibles de l'appelant).
        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        var resultatB = await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        // resultatB.Recus compte TOUTES les entités reçues (toutes tables confondues) :
        // ce curseur=0 embarque aussi les entités créées côté serveur pendant l'amorçage
        // et la création du statut ACTIF (utilisateur admin, rôle, statut...), donc
        // strictement supérieur à nombreEleves plutôt qu'égal — vérifié empiriquement
        // (506 reçus au total pour 501 élèves). La preuve de pagination proprement dite
        // porte sur le comptage ciblé des élèves ci-dessous.
        Assert.True(resultatB.Recus >= nombreEleves, $"Attendu au moins {nombreEleves} changements reçus, obtenu {resultatB.Recus}.");
        var nombreRecu = await contexteB.Eleves.CountAsync(TestContext.Current.CancellationToken);
        Assert.Equal(nombreEleves, nombreRecu);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    /// <summary>
    /// RAPPORT.md §83 : bug réel trouvé sur des données de production — un paiement
    /// enregistré juste après avoir assigné des frais à un élève était silencieusement
    /// effacé après synchronisation (l'échéancier revenait à "rien payé"). Reproduit ici
    /// l'enchaînement réel (créer l'échéancier, encaisser tout de suite, TOUS LES DEUX
    /// encore hors ligne) : la Création et la Modification de la MÊME table partent dans
    /// le MÊME lot poussé, traitées dans l'ordre chronologique mais chacune dans son
    /// propre SaveChanges (VersionProtocole 2, voir PousserChangementsHandler). Sans le
    /// correctif, HorodatageChampsInterceptor réhorodate sans condition les champs de la
    /// Création lors de sa matérialisation serveur avec l'heure de TRAITEMENT — plus
    /// récente que l'horodatage, pourtant réel, de la Modification déjà posé par
    /// FusionChampsHelper côté client avant même le premier envoi — et la Modification
    /// perd alors la fusion suivante à tort, sans qu'aucun conflit ne soit détecté
    /// (les horodatages diffèrent, FusionChampsHelper ne journalise un conflit que pour
    /// des horodatages ÉGAUX portant des valeurs différentes).
    /// </summary>
    [Fact]
    public async Task Un_paiement_applique_avant_la_premiere_synchronisation_de_son_echeancier_nest_pas_efface()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, etablissementId) = await ObtenirClientAuthentifieAsync(suffixe);

        var reponseStatut = await client.PostAsJsonAsync("/api/statuts-eleves", new CreerStatutEleveRequeteApi($"ACTIF-{suffixe}", "Actif"), TestContext.Current.CancellationToken);
        reponseStatut.EnsureSuccessStatusCode();
        var statutEleveId = await reponseStatut.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseEleve = await client.PostAsJsonAsync("/api/eleves", new CreerEleveRequeteApi($"NE-{suffixe}", "Test", "Paiement", new DateTime(2012, 1, 1), statutEleveId, null), TestContext.Current.CancellationToken);
        reponseEleve.EnsureSuccessStatusCode();
        var eleveId = await reponseEleve.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseType = await client.PostAsJsonAsync("/api/types-frais", new CreerTypeFraisRequeteApi($"Scolarite-{suffixe}", null, true, true, null), TestContext.Current.CancellationToken);
        reponseType.EnsureSuccessStatusCode();
        var typeFraisId = await reponseType.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponsePeriode = await client.PostAsJsonAsync("/api/periodes-frais", new CreerPeriodeFraisRequeteApi($"T1-{suffixe}", "Trimestre 1"), TestContext.Current.CancellationToken);
        reponsePeriode.EnsureSuccessStatusCode();
        var periodeFraisId = await reponsePeriode.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var reponseModePaiement = await client.PostAsJsonAsync("/api/modes-paiement", new CreerModePaiementRequeteApi($"ESPECES-{suffixe}", "Espèces"), TestContext.Current.CancellationToken);
        reponseModePaiement.EnsureSuccessStatusCode();
        var modePaiementId = await reponseModePaiement.Content.ReadFromJsonAsync<Guid>(TestContext.Current.CancellationToken);

        var appareilAId = Guid.NewGuid();
        var contexteA = CreerBaseLocale(out var cheminA);

        var echeancier = new GenieSoft.Domain.Entities.Echeancier(etablissementId, eleveId, typeFraisId, periodeFraisId, Guid.Parse("20262027-0000-0000-0000-000000000001"), 100000m, null);
        var echeancierId = echeancier.Id;
        contexteA.Echeanciers.Add(echeancier);
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Le paiement est appliqué AVANT toute synchronisation — reproduit l'enchaînement
        // réel (créer l'échéancier, encaisser tout de suite), tous deux encore hors ligne
        // au moment où le premier push partira.
        // Finances, Travail 1a : le serveur déduit le payé des lignes Paiement, il faut donc la ligne, pas seulement le payé local.
        echeancier.AppliquerPaiement(40000m, DateTime.UtcNow);
        new LocalPaiementRepository(contexteA).Ajouter(new GenieSoft.Domain.Entities.Paiement(
            etablissementId, eleveId, echeancierId, 40000m, DateTime.UtcNow, modePaiementId, "TXN-TEST", enregistrePar: null));
        await contexteA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var moteurA = new MoteurSynchronisation(contexteA);
        var resultat = await moteurA.SynchroniserAsync(appareilAId, client, curseurActuel: 0, TestContext.Current.CancellationToken);
        Assert.Equal(3, resultat.EnvoyesAvecSucces); // Création de l'échéancier + Modification + Création du paiement
        Assert.Equal(0, resultat.Conflits);

        // curseurActuel: 0 fait aussi tirer la propre boucle de pull de moteurA — donc
        // contexteA reçoit l'écho de son propre push (passe par FusionChampsHelper comme
        // n'importe quel autre appareil) et doit garder le paiement, pas seulement
        // l'appareil B qui n'a jamais rien poussé lui-même.
        contexteA.ChangeTracker.Clear();
        var echeancierApresProprePull = await contexteA.Echeanciers.FirstOrDefaultAsync(
            e => e.Id == echeancierId, TestContext.Current.CancellationToken);
        Assert.NotNull(echeancierApresProprePull);
        Assert.Equal(40000m, echeancierApresProprePull!.MontantPaye);
        Assert.Equal(60000m, echeancierApresProprePull.Solde);

        // Un second appareil, qui n'a jamais rien vu, tire tout depuis zéro — doit
        // recevoir l'échéancier déjà payé, jamais son état pré-paiement.
        var appareilBId = Guid.NewGuid();
        var contexteB = CreerBaseLocale(out var cheminB);
        var moteurB = new MoteurSynchronisation(contexteB);
        await moteurB.SynchroniserAsync(appareilBId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var echeancierRecuParB = await contexteB.Echeanciers.FirstOrDefaultAsync(
            e => e.Id == echeancierId, TestContext.Current.CancellationToken);
        Assert.NotNull(echeancierRecuParB);
        Assert.Equal(40000m, echeancierRecuParB!.MontantPaye);
        Assert.Equal(60000m, echeancierRecuParB.Solde);

        await contexteA.DisposeAsync();
        await contexteB.DisposeAsync();
        File.Delete(cheminA);
        File.Delete(cheminB);
    }

    /// <summary>RAPPORT.md §84/85 : un vrai cycle de synchronisation (push+pull, pas un mock) doit
    /// maintenant enregistrer l'appareil côté serveur et journaliser le cycle comme Terminee — c'est
    /// exactement ce qui manquait avant ce lot (le dashboard de contrôle restait vide malgré une
    /// synchro réelle).</summary>
    [Fact]
    public async Task Une_synchronisation_reussie_enregistre_l_appareil_et_journalise_le_cycle_comme_termine()
    {
        var suffixe = Guid.NewGuid().ToString("N")[..8];
        var (client, _) = await ObtenirClientAuthentifieAsync(suffixe);
        var appareilId = Guid.NewGuid();
        var contexte = CreerBaseLocale(out var chemin);

        var resultat = await new MoteurSynchronisation(contexte).SynchroniserAsync(
            appareilId, client, curseurActuel: 0, TestContext.Current.CancellationToken);

        var reponseAppareils = await client.GetAsync("/api/appareils", TestContext.Current.CancellationToken);
        reponseAppareils.EnsureSuccessStatusCode();
        var appareils = await reponseAppareils.Content.ReadFromJsonAsync<List<AppareilDto>>(cancellationToken: TestContext.Current.CancellationToken);
        var appareil = Assert.Single(appareils!, a => a.Id == appareilId);
        Assert.Equal(Environment.MachineName, appareil.NomAppareil);
        Assert.Equal("Desktop", appareil.TypeAppareil);

        var reponseJournaux = await client.GetAsync($"/api/journaux-synchronisation?appareilId={appareilId}", TestContext.Current.CancellationToken);
        reponseJournaux.EnsureSuccessStatusCode();
        var journaux = await reponseJournaux.Content.ReadFromJsonAsync<List<JournalSynchronisationDto>>(cancellationToken: TestContext.Current.CancellationToken);
        var journal = Assert.Single(journaux!);
        Assert.Equal(StatutSynchronisation.Terminee, journal.Statut);
        Assert.Equal(resultat.EnvoyesAvecSucces, journal.EnregistrementsPousses);
        Assert.Equal(resultat.Recus, journal.EnregistrementsTires);

        await contexte.DisposeAsync();
        File.Delete(chemin);
    }
}
