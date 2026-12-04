using System.Net;
using System.Net.Http.Json;
using GenieSoft.Contracts.Synchronisation;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

/// <summary>Quarantaine, ordre d'envoi et réception résiliente du moteur — sans Docker : le serveur est un HttpMessageHandler factice.</summary>
public class MoteurSynchronisationQuarantaineTests : IDisposable
{
    private readonly List<string> _fichiers = new();
    private readonly List<GenieSoftLocalDbContext> _contextes = new();

    public void Dispose()
    {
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
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-quar-{Guid.NewGuid()}.db");
        _fichiers.Add(chemin);
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        contexte.Database.EnsureCreated();
        MigrationsLocales.Appliquer(contexte);
        _contextes.Add(contexte);
        return contexte;
    }

    private sealed record RequeteCreerAppareilFactice(Guid AppareilId, string NomAppareil, string TypeAppareil, string? EmpreinteMaterielle = null);
    private sealed record RequeteCommencerSynchronisationFactice(Guid AppareilId);
    private sealed record RequeteTerminerSynchronisationFactice(int EnregistrementsPousses, int EnregistrementsTires);

    private sealed class ServeurFactice : HttpMessageHandler
    {
        public List<PousserChangementsRequeteDto> Pushes { get; } = new();
        public int NbPulls { get; private set; }
        public Func<PousserChangementsRequeteDto, PousserChangementsReponseDto> RepondrePush { get; set; } =
            r => new PousserChangementsReponseDto(r.Changements.Select(c => new ResultatChangementDto(c.IdChangementClient, "Applique", null)).ToList());
        public TirerChangementsReponseDto ReponsePull { get; set; } = new(new List<ChangementEntrantDto>(), 5, PlusDeChangements: false);
        public bool PullEchoue { get; set; }

        // Bookkeeping (dashboard de contrôle, RAPPORT.md §84/85) : enregistrés pour preuve, jamais
        // nécessaires au comportement push/pull lui-même (voir ServeurFactice.SendAsync fallback 404
        // déjà utilisé par les tests existants ci-dessus — ces nouvelles routes ont une réponse
        // par défaut réussie ici, contrairement au comportement 404 par défaut pour tout le reste).
        public List<RequeteCreerAppareilFactice> AppareilsCrees { get; } = new();
        public int NbCommencer { get; private set; }
        public List<RequeteTerminerSynchronisationFactice> Terminaisons { get; } = new();
        public int NbEchecs { get; private set; }
        public Guid JournalIdRenvoye { get; set; } = Guid.NewGuid();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage requete, CancellationToken ct)
        {
            if (requete.Method == HttpMethod.Post && requete.RequestUri!.AbsolutePath.EndsWith("api/sync/push"))
            {
                var corps = await requete.Content!.ReadFromJsonAsync<PousserChangementsRequeteDto>(cancellationToken: ct);
                Pushes.Add(corps!);
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(RepondrePush(corps!)) };
            }

            if (requete.Method == HttpMethod.Get && requete.RequestUri!.AbsolutePath.EndsWith("api/sync/pull"))
            {
                NbPulls++;
                if (PullEchoue)
                {
                    return new HttpResponseMessage(HttpStatusCode.InternalServerError);
                }
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(ReponsePull) };
            }

            if (requete.Method == HttpMethod.Post && requete.RequestUri!.AbsolutePath.EndsWith("api/appareils"))
            {
                var corps = await requete.Content!.ReadFromJsonAsync<RequeteCreerAppareilFactice>(cancellationToken: ct);
                AppareilsCrees.Add(corps!);
                return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(corps!.AppareilId) };
            }

            if (requete.Method == HttpMethod.Post && requete.RequestUri!.AbsolutePath.EndsWith("api/journaux-synchronisation/commencer"))
            {
                NbCommencer++;
                return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(JournalIdRenvoye) };
            }

            if (requete.Method == HttpMethod.Post && requete.RequestUri!.AbsolutePath.EndsWith("/terminer"))
            {
                var corps = await requete.Content!.ReadFromJsonAsync<RequeteTerminerSynchronisationFactice>(cancellationToken: ct);
                Terminaisons.Add(corps!);
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }

            if (requete.Method == HttpMethod.Post && requete.RequestUri!.AbsolutePath.EndsWith("/echouer"))
            {
                NbEchecs++;
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }
    }

    private static HttpClient Client(HttpMessageHandler serveur) => new(serveur) { BaseAddress = new Uri("http://faux.local/") };

    private static ChangementSortant Ligne(DateTime? date = null) =>
        new("eleve", Guid.NewGuid(), "Creation", "{}", "{}", date ?? DateTime.UtcNow);

    private static PousserChangementsReponseDto Reponse(params (Guid Id, string Statut, string? Motif)[] resultats) =>
        new(resultats.Select(r => new ResultatChangementDto(r.Id, r.Statut, null, r.Motif)).ToList());

    [Fact]
    public async Task Un_rejet_est_compte_sans_quarantaine_immediate_et_la_reception_a_quand_meme_lieu()
    {
        var contexte = CreerBase();
        var ligne = Ligne();
        contexte.ChangementsSortants.Add(ligne);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        var serveur = new ServeurFactice { RepondrePush = _ => Reponse((ligne.Id, "Rejete", "doublon")) };

        var resultat = await new MoteurSynchronisation(contexte).SynchroniserAsync(Guid.NewGuid(), Client(serveur), 0, TestContext.Current.CancellationToken);

        var relue = await contexte.ChangementsSortants.AsNoTracking().SingleAsync(c => c.Id == ligne.Id, TestContext.Current.CancellationToken);
        Assert.Equal(1, relue.NbTentatives);
        Assert.Equal("doublon", relue.DerniereErreur);
        Assert.False(relue.EnQuarantaine);
        Assert.False(relue.EstEnvoye);
        Assert.Equal(1, resultat.Rejetes);
        Assert.Equal(1, serveur.NbPulls);
    }

    [Fact]
    public async Task Travail12e_une_saisie_dans_une_annee_cloturee_part_en_quarantaine_des_le_premier_refus()
    {
        var contexte = CreerBase();
        var ligne = Ligne();
        contexte.ChangementsSortants.Add(ligne);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        var motif = GenieSoft.Domain.Entities.AnneeScolaire.MessageAnneeCloturee;
        var serveur = new ServeurFactice { RepondrePush = _ => Reponse((ligne.Id, "Rejete", motif)) };

        await new MoteurSynchronisation(contexte).SynchroniserAsync(Guid.NewGuid(), Client(serveur), 0, TestContext.Current.CancellationToken);

        var relue = await contexte.ChangementsSortants.AsNoTracking().SingleAsync(c => c.Id == ligne.Id, TestContext.Current.CancellationToken);
        Assert.True(relue.EnQuarantaine);
        Assert.Equal(motif, relue.DerniereErreur);
        Assert.False(relue.EstEnvoye);
    }

    [Fact]
    public async Task La_3e_tentative_met_en_quarantaine_et_un_4e_cycle_n_envoie_plus_la_ligne()
    {
        var contexte = CreerBase();
        var ligne = Ligne();
        contexte.ChangementsSortants.Add(ligne);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        var serveur = new ServeurFactice { RepondrePush = r => Reponse((ligne.Id, "Rejete", "doublon")) };
        var moteur = new MoteurSynchronisation(contexte);

        for (var i = 0; i < 3; i++)
        {
            await moteur.SynchroniserAsync(Guid.NewGuid(), Client(serveur), 0, TestContext.Current.CancellationToken);
        }

        var relue = await contexte.ChangementsSortants.AsNoTracking().SingleAsync(c => c.Id == ligne.Id, TestContext.Current.CancellationToken);
        Assert.True(relue.EnQuarantaine);
        Assert.NotNull(relue.DateQuarantaine);
        Assert.Equal(3, serveur.Pushes.Count);

        await moteur.SynchroniserAsync(Guid.NewGuid(), Client(serveur), 0, TestContext.Current.CancellationToken);

        Assert.Equal(3, serveur.Pushes.Count);
    }

    /// <summary>Travail 7d : un serveur dont la mise à jour n'est pas appliquée n'envoie jamais une saisie en quarantaine ; elle attend.</summary>
    [Fact]
    public async Task Un_serveur_pas_a_jour_ne_met_jamais_en_quarantaine()
    {
        var contexte = CreerBase();
        var ligne = Ligne();
        contexte.ChangementsSortants.Add(ligne);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        var serveur = new ServeurFactice { RepondrePush = _ => Reponse((ligne.Id, "Rejete", MotifsRejetSynchronisation.ServeurPasAJour)) };
        var moteur = new MoteurSynchronisation(contexte);

        for (var i = 0; i < 4; i++)
            await moteur.SynchroniserAsync(Guid.NewGuid(), Client(serveur), 0, TestContext.Current.CancellationToken);

        var relue = await contexte.ChangementsSortants.AsNoTracking().SingleAsync(c => c.Id == ligne.Id, TestContext.Current.CancellationToken);
        Assert.False(relue.EnQuarantaine);
        Assert.Equal(0, relue.NbTentatives);
        Assert.Equal(4, serveur.Pushes.Count);
    }

    [Fact]
    public async Task Le_reste_passe_quand_une_ligne_est_rejetee()
    {
        var contexte = CreerBase();
        var maintenant = DateTime.UtcNow;
        var premiere = Ligne(maintenant.AddMinutes(-2));
        var seconde = Ligne(maintenant.AddMinutes(-1));
        contexte.ChangementsSortants.AddRange(premiere, seconde);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        var serveur = new ServeurFactice { RepondrePush = _ => Reponse((premiere.Id, "Rejete", "non"), (seconde.Id, "Applique", null)) };

        var resultat = await new MoteurSynchronisation(contexte).SynchroniserAsync(Guid.NewGuid(), Client(serveur), 0, TestContext.Current.CancellationToken);

        var relue = await contexte.ChangementsSortants.AsNoTracking().SingleAsync(c => c.Id == seconde.Id, TestContext.Current.CancellationToken);
        Assert.True(relue.EstEnvoye);
        Assert.Equal(1, resultat.EnvoyesAvecSucces);
        Assert.Equal(1, resultat.Rejetes);
    }

    [Fact]
    public async Task Un_rejet_l_emporte_sur_un_resultat_Applique_du_meme_id_et_la_ligne_est_comptee_une_fois()
    {
        var contexte = CreerBase();
        var ligne = Ligne();
        contexte.ChangementsSortants.Add(ligne);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        var serveur = new ServeurFactice { RepondrePush = _ => Reponse((ligne.Id, "Applique", null), (ligne.Id, "Rejete", "doublon")) };

        var resultat = await new MoteurSynchronisation(contexte).SynchroniserAsync(Guid.NewGuid(), Client(serveur), 0, TestContext.Current.CancellationToken);

        var relue = await contexte.ChangementsSortants.AsNoTracking().SingleAsync(c => c.Id == ligne.Id, TestContext.Current.CancellationToken);
        Assert.False(relue.EstEnvoye);
        Assert.Equal(1, relue.NbTentatives);
        Assert.Equal(1, resultat.Rejetes);
        Assert.Equal(0, resultat.EnvoyesAvecSucces);
        Assert.Equal(0, resultat.Conflits);
    }

    [Fact]
    public async Task Le_curseur_n_avance_pas_quand_tous_les_elements_recus_echouent()
    {
        var etablissementId = Guid.NewGuid();
        var contexte = CreerBase();
        contexte.Utilisateurs.Add(new GenieSoft.Domain.Entities.Utilisateur(etablissementId, "dup", "hash", "Local"));
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        // Deux bases SOURCES distinctes (pas la même) : "dup" porte un index unique par
        // établissement — les deux utilisateurs distants ne peuvent coexister dans la même base.
        var u1 = new GenieSoft.Domain.Entities.Utilisateur(etablissementId, "dup", "h1", "D1");
        var source1 = CreerBase();
        source1.Utilisateurs.Add(u1);
        source1.SaveChanges();
        var u2 = new GenieSoft.Domain.Entities.Utilisateur(etablissementId, "dup", "h2", "D2");
        var source2 = CreerBase();
        source2.Utilisateurs.Add(u2);
        source2.SaveChanges();
        var d1 = DtoDepuisSansOutbox(u1);
        var d2 = DtoDepuisSansOutbox(u2);
        var serveur = new ServeurFactice { ReponsePull = new TirerChangementsReponseDto(new[] { d1, d2 }, 42, PlusDeChangements: false) };

        var resultat = await new MoteurSynchronisation(contexte).SynchroniserAsync(Guid.NewGuid(), Client(serveur), 7, TestContext.Current.CancellationToken);

        Assert.Equal(2, resultat.Ignores);
        Assert.Equal(7, resultat.NouveauCurseur);
    }

    [Fact]
    public async Task La_boucle_s_arrete_si_le_curseur_n_avance_plus_meme_quand_PlusDeChangements_reste_vrai()
    {
        var contexte = CreerBase();
        var serveur = new ServeurFactice
        {
            ReponsePull = new TirerChangementsReponseDto(new List<ChangementEntrantDto>(), 5, PlusDeChangements: true)
        };
        using var garde = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        garde.CancelAfter(TimeSpan.FromSeconds(10));

        var resultat = await new MoteurSynchronisation(contexte).SynchroniserAsync(Guid.NewGuid(), Client(serveur), 0, garde.Token);

        Assert.Equal(2, serveur.NbPulls);
        Assert.Equal(5, resultat.NouveauCurseur);
    }

    [Fact]
    public async Task Les_changements_sont_envoyes_tries_par_date_d_enregistrement()
    {
        var contexte = CreerBase();
        var t = DateTime.UtcNow;
        var recente = Ligne(t);
        var ancienne = Ligne(t.AddMinutes(-10));
        var milieu = Ligne(t.AddMinutes(-5));
        contexte.ChangementsSortants.AddRange(recente, ancienne, milieu);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        var serveur = new ServeurFactice();

        await new MoteurSynchronisation(contexte).SynchroniserAsync(Guid.NewGuid(), Client(serveur), 0, TestContext.Current.CancellationToken);

        var ids = serveur.Pushes.Single().Changements.Select(c => c.IdChangementClient).ToList();
        Assert.Equal(new[] { ancienne.Id, milieu.Id, recente.Id }, ids);
    }

    [Fact]
    public async Task Un_paiement_enregistre_avant_le_recu_qu_il_reference_est_quand_meme_pousse_apres_lui()
    {
        // Reproduit le bug réel (RAPPORT.md / journal du 2026-09-29, fix-wave pagination) :
        // OutboxSaveChangesInterceptor.Enfiler peut enregistrer "paiement" avant "recu"
        // dans le même SaveChanges (même horodatage ou horodatage antérieur), alors que
        // Paiement.RecuId référence ce Recu — un tri par seule DateEnregistrement pousse
        // alors le paiement avant que le reçu n'existe côté serveur (violation FK).
        var contexte = CreerBase();
        var maintenant = DateTime.UtcNow;
        var changementPaiement = new ChangementSortant("paiement", Guid.NewGuid(), "Creation", "{}", "{}", maintenant);
        var changementRecu = new ChangementSortant("recu", Guid.NewGuid(), "Creation", "{}", "{}", maintenant);
        contexte.ChangementsSortants.AddRange(changementPaiement, changementRecu);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        var serveur = new ServeurFactice();

        await new MoteurSynchronisation(contexte).SynchroniserAsync(Guid.NewGuid(), Client(serveur), 0, TestContext.Current.CancellationToken);

        var tables = serveur.Pushes.Single().Changements.Select(c => c.NomTable).ToList();
        Assert.Equal(new[] { "recu", "paiement" }, tables);
    }

    [Fact]
    public async Task Un_id_de_resultat_inattendu_est_ignore_sans_exception()
    {
        var contexte = CreerBase();
        var ligne = Ligne();
        contexte.ChangementsSortants.Add(ligne);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        var serveur = new ServeurFactice { RepondrePush = _ => Reponse((Guid.NewGuid(), "Applique", null), (ligne.Id, "Applique", null)) };

        var resultat = await new MoteurSynchronisation(contexte).SynchroniserAsync(Guid.NewGuid(), Client(serveur), 0, TestContext.Current.CancellationToken);

        Assert.Equal(1, resultat.EnvoyesAvecSucces);
    }

    [Fact]
    public async Task Le_client_envoie_la_version_de_protocole_2()
    {
        var contexte = CreerBase();
        contexte.ChangementsSortants.Add(Ligne());
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        var serveur = new ServeurFactice();

        await new MoteurSynchronisation(contexte).SynchroniserAsync(Guid.NewGuid(), Client(serveur), 0, TestContext.Current.CancellationToken);

        Assert.Equal(MoteurSynchronisation.VersionProtocolePoste, serveur.Pushes.Single().VersionProtocole);
    }

    private ChangementEntrantDto DtoDepuis(Action<GenieSoftLocalDbContext> ajouter)
    {
        var source = CreerBase();
        ajouter(source);
        source.SaveChanges();
        var c = source.ChangementsSortants.AsNoTracking().OrderBy(x => x.DateEnregistrement).First();
        return new ChangementEntrantDto(
            c.Id, c.NomTable, c.EnregistrementId, c.TypeOperation,
            System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, System.Text.Json.JsonElement>>(c.ChampsJson)!,
            System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, DateTime>>(c.HorodatagesChampsJson)!);
    }

    /// <summary>Construit le DTO entrant directement depuis l'entité, sans passer par l'Outbox —
    /// nécessaire pour "utilisateur" depuis le correctif du 2026-10-24 (Point 4 de l'audit,
    /// OutboxSaveChangesInterceptor n'enfile plus jamais cette table, que le serveur refuse par
    /// conception au PUSH ; ce correctif ne change rien à la réception au PULL testée ici, qui
    /// reste un scénario réel : les comptes créés par les endpoits dédiés sont bien distribués aux
    /// postes hors-ligne par le pull générique, seule leur modification locale est désormais bloquée
    /// en amont).</summary>
    private static ChangementEntrantDto DtoDepuisSansOutbox(GenieSoft.Domain.Common.EntiteBase entite)
    {
        var horodatages = entite.ObtenirHorodatagesChamps();
        var champs = GenieSoft.Domain.Common.FusionChampsHelper.ExtraireChamps(entite, horodatages.Keys);
        return new ChangementEntrantDto(Guid.NewGuid(), entite.GetType().Name.ToLowerInvariant(), entite.Id, "Creation", champs, horodatages);
    }

    [Fact]
    public async Task Un_doublon_local_a_la_reception_est_ignore_et_le_reste_du_pull_est_applique()
    {
        var etablissementId = Guid.NewGuid();
        var contexte = CreerBase();
        contexte.Utilisateurs.Add(new GenieSoft.Domain.Entities.Utilisateur(etablissementId, "dup", "hash", "Local"));
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

        var utilisateurDistant = new GenieSoft.Domain.Entities.Utilisateur(etablissementId, "dup", "hash2", "Distant");
        var baseDistante = CreerBase();
        baseDistante.Utilisateurs.Add(utilisateurDistant);
        baseDistante.SaveChanges();
        var doublon = DtoDepuisSansOutbox(utilisateurDistant);
        var statut = new GenieSoft.Domain.Entities.StatutEleve("OK-QUAR", "Valide", systeme: false, etablissementId);
        var valide = DtoDepuis(c => c.StatutsEleves.Add(statut));
        var serveur = new ServeurFactice { ReponsePull = new TirerChangementsReponseDto(new[] { doublon, valide }, 42, PlusDeChangements: false) };

        var resultat = await new MoteurSynchronisation(contexte).SynchroniserAsync(Guid.NewGuid(), Client(serveur), 0, TestContext.Current.CancellationToken);

        Assert.Equal(1, resultat.Ignores);
        Assert.Equal(42, resultat.NouveauCurseur);
        Assert.False(contexte.ApplicationDistanteEnCours);
        Assert.NotNull(await contexte.StatutsEleves.AsNoTracking().FirstOrDefaultAsync(s => s.Id == statut.Id, TestContext.Current.CancellationToken));
        Assert.Equal(1, await contexte.Utilisateurs.AsNoTracking().CountAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>RAPPORT.md §84/85 : preuve que le cycle enregistre bien l'appareil (une fois, avec
    /// le MÊME id que celui passé à SynchroniserAsync — jamais un second id généré côté serveur) et
    /// journalise le cycle comme Terminee avec les bons compteurs, sans jamais appeler "échouer".</summary>
    [Fact]
    public async Task Un_cycle_reussi_enregistre_l_appareil_et_termine_le_journal_avec_les_bons_compteurs()
    {
        var contexte = CreerBase();
        contexte.ChangementsSortants.Add(Ligne());
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        var serveur = new ServeurFactice
        {
            ReponsePull = new TirerChangementsReponseDto(new List<ChangementEntrantDto> { }, 5, PlusDeChangements: false),
        };
        var appareilId = Guid.NewGuid();

        var resultat = await new MoteurSynchronisation(contexte).SynchroniserAsync(appareilId, Client(serveur), 0, TestContext.Current.CancellationToken);

        var appareilCree = Assert.Single(serveur.AppareilsCrees);
        Assert.Equal(appareilId, appareilCree.AppareilId);
        Assert.Equal(1, serveur.NbCommencer);
        var terminaison = Assert.Single(serveur.Terminaisons);
        Assert.Equal(resultat.EnvoyesAvecSucces, terminaison.EnregistrementsPousses);
        Assert.Equal(resultat.Recus, terminaison.EnregistrementsTires);
        Assert.Equal(0, serveur.NbEchecs);
    }

    /// <summary>Tâche 8 : le serveur doit pouvoir détecter un changement de machine à partir de
    /// l'enregistrement d'appareil fait à chaque cycle — l'empreinte matérielle (Tâche 7,
    /// GestionnaireEmpreinteMaterielle.Calculer()) doit donc voyager dans ce POST api/appareils,
    /// jamais vide ni nulle.</summary>
    [Fact]
    public async Task SynchroniserAsync_envoie_lempreinte_materielle_a_lenregistrement_de_lappareil()
    {
        var contexte = CreerBase();
        var serveur = new ServeurFactice();
        var appareilId = Guid.NewGuid();

        await new MoteurSynchronisation(contexte).SynchroniserAsync(appareilId, Client(serveur), 0, TestContext.Current.CancellationToken);

        var appareilCree = Assert.Single(serveur.AppareilsCrees);
        Assert.False(string.IsNullOrEmpty(appareilCree.EmpreinteMaterielle));
    }

    /// <summary>Si le pull échoue (ex. serveur indisponible), le journal doit être marqué "échoué",
    /// jamais "terminé" — et cette journalisation best-effort ne doit JAMAIS remplacer/masquer
    /// l'exception réelle, qui doit continuer à se propager normalement à l'appelant.</summary>
    [Fact]
    public async Task Un_cycle_en_echec_marque_le_journal_comme_echoue_et_relance_l_exception_d_origine()
    {
        var contexte = CreerBase();
        var serveur = new ServeurFactice { PullEchoue = true };
        var appareilId = Guid.NewGuid();

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            new MoteurSynchronisation(contexte).SynchroniserAsync(appareilId, Client(serveur), 0, TestContext.Current.CancellationToken));

        Assert.Equal(1, serveur.NbCommencer);
        Assert.Empty(serveur.Terminaisons);
        Assert.Equal(1, serveur.NbEchecs);
    }

    /// <summary>Même si l'enregistrement/le journal (bookkeeping) échouent entièrement (ex. 403,
    /// compte sans la permission requise), le push/pull réel doit continuer à fonctionner — c'est
    /// la garantie centrale de ce câblage : jamais bloquant pour la synchro.</summary>
    [Fact]
    public async Task Un_bookkeeping_qui_echoue_integralement_n_empeche_pas_la_synchro_reelle()
    {
        var contexte = CreerBase();
        contexte.ChangementsSortants.Add(Ligne());
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        var serveur = new ServeurFactice403BookkeepingSeulement();

        var resultat = await new MoteurSynchronisation(contexte).SynchroniserAsync(Guid.NewGuid(), Client(serveur), 0, TestContext.Current.CancellationToken);

        Assert.Equal(1, resultat.EnvoyesAvecSucces);
        Assert.Single(serveur.Pushes);
    }

    // Anomalies signalées le 2026-10-27 : photos et cartes rejetées par un serveur pas encore redéployé, et acceptations des conditions
    // poussées avec le jeton d'une autre personne — toutes parties en quarantaine pour de bon alors que la donnée était juste.

    private static ChangementSortant Acceptation(Guid utilisateurId) =>
        new("acceptationconditions", Guid.NewGuid(), "Creation", $$"""{"UtilisateurId":"{{utilisateurId}}"}""", "{}", DateTime.UtcNow);

    [Fact]
    public async Task L_acceptation_d_une_autre_personne_attend_que_son_titulaire_synchronise()
    {
        var contexte = CreerBase();
        var connecte = Guid.NewGuid();
        var sienne = Acceptation(connecte);
        var celleDUnCollegue = Acceptation(Guid.NewGuid());
        contexte.ChangementsSortants.AddRange(sienne, celleDUnCollegue);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        var serveur = new ServeurFactice();

        await new MoteurSynchronisation(contexte).SynchroniserAsync(
            Guid.NewGuid(), Client(serveur), 0, TestContext.Current.CancellationToken, utilisateurConnecte: connecte);

        Assert.Equal([sienne.Id], serveur.Pushes.Single().Changements.Select(c => c.IdChangementClient));
        var enAttente = await contexte.ChangementsSortants.AsNoTracking().SingleAsync(c => c.Id == celleDUnCollegue.Id, TestContext.Current.CancellationToken);
        Assert.False(enAttente.EstEnvoye);
        Assert.Equal(0, enAttente.NbTentatives);
    }

    [Fact]
    public async Task Une_table_que_le_serveur_ne_connait_pas_encore_ne_met_jamais_la_ligne_en_quarantaine()
    {
        var contexte = CreerBase();
        var photo = new ChangementSortant("photoeleve", Guid.NewGuid(), "Creation", "{}", "{}", DateTime.UtcNow);
        contexte.ChangementsSortants.Add(photo);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        var serveur = new ServeurFactice { RepondrePush = _ => Reponse((photo.Id, "Rejete", "Synchronisation de la table 'photoeleve' non supportée.")) };
        var moteur = new MoteurSynchronisation(contexte);

        for (var i = 0; i < MoteurSynchronisation.MaxTentatives + 1; i++)
            await moteur.SynchroniserAsync(Guid.NewGuid(), Client(serveur), 0, TestContext.Current.CancellationToken);

        var relue = await contexte.ChangementsSortants.AsNoTracking().SingleAsync(c => c.Id == photo.Id, TestContext.Current.CancellationToken);
        Assert.False(relue.EnQuarantaine);
        Assert.False(relue.EstEnvoye);
        Assert.Equal("Synchronisation de la table 'photoeleve' non supportée.", relue.DerniereErreur);
        Assert.Equal(MoteurSynchronisation.MaxTentatives + 1, serveur.Pushes.Count);
    }

    [Theory]
    [InlineData("Synchronisation de la table 'cartescolaire' non supportée.")]
    [InlineData("Chacun ne peut enregistrer que sa propre acceptation des conditions d'utilisation.")]
    public async Task Une_ligne_deja_en_quarantaine_pour_un_rejet_temporaire_repart_au_cycle_suivant(string motif)
    {
        var contexte = CreerBase();
        var ligne = Ligne();
        for (var i = 0; i < MoteurSynchronisation.MaxTentatives; i++) ligne.EnregistrerRejet(motif, MoteurSynchronisation.MaxTentatives);
        var vraieErreur = Ligne();
        for (var i = 0; i < MoteurSynchronisation.MaxTentatives; i++) vraieErreur.EnregistrerRejet("doublon", MoteurSynchronisation.MaxTentatives);
        contexte.ChangementsSortants.AddRange(ligne, vraieErreur);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
        var serveur = new ServeurFactice();

        await new MoteurSynchronisation(contexte).SynchroniserAsync(Guid.NewGuid(), Client(serveur), 0, TestContext.Current.CancellationToken);

        Assert.Equal([ligne.Id], serveur.Pushes.Single().Changements.Select(c => c.IdChangementClient));
        var relue = await contexte.ChangementsSortants.AsNoTracking().SingleAsync(c => c.Id == ligne.Id, TestContext.Current.CancellationToken);
        Assert.True(relue.EstEnvoye);
        Assert.False(relue.EnQuarantaine);
        Assert.True((await contexte.ChangementsSortants.AsNoTracking().SingleAsync(c => c.Id == vraieErreur.Id, TestContext.Current.CancellationToken)).EnQuarantaine);
    }

    private sealed class ServeurFactice403BookkeepingSeulement : HttpMessageHandler
    {
        public List<PousserChangementsRequeteDto> Pushes { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage requete, CancellationToken ct)
        {
            if (requete.Method == HttpMethod.Post && requete.RequestUri!.AbsolutePath.EndsWith("api/sync/push"))
            {
                var corps = await requete.Content!.ReadFromJsonAsync<PousserChangementsRequeteDto>(cancellationToken: ct);
                Pushes.Add(corps!);
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new PousserChangementsReponseDto(
                        corps!.Changements.Select(c => new ResultatChangementDto(c.IdChangementClient, "Applique", null)).ToList())),
                };
            }

            if (requete.Method == HttpMethod.Get && requete.RequestUri!.AbsolutePath.EndsWith("api/sync/pull"))
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new TirerChangementsReponseDto(new List<ChangementEntrantDto>(), 5, PlusDeChangements: false)),
                };
            }

            // appareils/journaux-synchronisation : 403 systématique, comme un compte sans la permission requise.
            return new HttpResponseMessage(HttpStatusCode.Forbidden);
        }
    }
}
