using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Couvre AnomaliesSynchronisationViewModel — nouvel écran, jamais
/// construit avant ce lot (voir
/// docs/superpowers/specs/2026-09-24-anomalies-synchronisation-design.md).</summary>
[Collection("État applicatif statique séquentiel")]
public class AnomaliesSynchronisationViewModelTests
{
    private sealed class FakeJournalConflitRepository : IJournalConflitRepository
    {
        public IReadOnlyList<JournalConflitApiDto> Conflits { get; set; } = [];
        public Exception? EchecChargement { get; set; }
        public Exception? EchecChangementStatut { get; set; }
        public List<StatutConflitApi?> FiltresDemandes { get; } = [];
        public List<(Guid Id, StatutConflitApi Statut)> ChangementsDemandes { get; } = [];

        public Task<IReadOnlyList<JournalConflitApiDto>> ObtenirConflitsAsync(StatutConflitApi? filtre, CancellationToken ct)
        {
            FiltresDemandes.Add(filtre);
            if (EchecChargement is not null) throw EchecChargement;
            IReadOnlyList<JournalConflitApiDto> resultat = filtre is null
                ? Conflits
                : Conflits.Where(c => c.Statut == filtre).ToList();
            return Task.FromResult(resultat);
        }

        public Task ChangerStatutAsync(Guid id, StatutConflitApi nouveauStatut, CancellationToken ct)
        {
            ChangementsDemandes.Add((id, nouveauStatut));
            if (EchecChangementStatut is not null) throw EchecChangementStatut;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeChangementsSortantsRepository : IChangementsSortantsRepository
    {
        public IReadOnlyList<ElementQuarantaineDto> Elements { get; set; } = [];
        public Exception? EchecChargement { get; set; }

        public Task<IReadOnlyList<ElementQuarantaineDto>> ObtenirEnQuarantaineAsync(CancellationToken ct) =>
            EchecChargement is not null ? throw EchecChargement : Task.FromResult(Elements);

        public Task<int> ObtenirNombreEnAttenteAutresComptesAsync(Guid utilisateurConnecte, CancellationToken ct) => Task.FromResult(0);

        public List<Guid> Renvoyes { get; } = [];
        public Exception? EchecRenvoi { get; set; }

        public Task<int> RenvoyerAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)
        {
            if (EchecRenvoi is not null) throw EchecRenvoi;
            Renvoyes.AddRange(ids);
            Elements = Elements.Where(e => !ids.Contains(e.Id)).ToList();
            return Task.FromResult(ids.Count);
        }

        public Task<int> ObtenirNombreEnAttenteAsync(CancellationToken ct) => Task.FromResult(0);
    }

    /// <summary>Les noms lus sur le poste (§225) ; aucun par défaut : l'écran garde les identifiants.</summary>
    private sealed class FauxLibelles : IServiceLibellesEnregistrements
    {
        public Dictionary<Guid, string> Noms { get; } = [];
        public Exception? Echec { get; set; }

        public Task<IReadOnlyDictionary<Guid, string>> ResoudreAsync(IReadOnlyCollection<(string Table, Guid Id)> enregistrements, CancellationToken ct) =>
            Echec is not null ? throw Echec : Task.FromResult<IReadOnlyDictionary<Guid, string>>(Noms);
    }

    private static AnomaliesSynchronisationViewModel CreerVm(
        IJournalConflitRepository serviceJournauxConflit,
        IChangementsSortantsRepository? serviceChangementsSortants = null,
        IServiceLibellesEnregistrements? libelles = null) =>
        new(serviceJournauxConflit, serviceChangementsSortants ?? new FakeChangementsSortantsRepository(), libelles ?? new FauxLibelles());

    private static async Task AttendreChargementAsync(AnomaliesSynchronisationViewModel vm)
    {
        for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);
    }

    [Fact]
    public async Task Constructeur_charge_les_conflits_reels()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var idConflit = Guid.NewGuid();
            var idEnregistrement = Guid.NewGuid();
            var service = new FakeJournalConflitRepository
            {
                Conflits = [new JournalConflitApiDto(idConflit, "eleve", idEnregistrement, StatutConflitApi.Detecte, DateTime.UtcNow, null)],
            };
            var vm = CreerVm(service);
            await AttendreChargementAsync(vm);

            Assert.Null(vm.ErreurChargement);
            Assert.Single(vm.Lignes);
            Assert.Equal("Élève", vm.Lignes[0].TableAffichee);
            Assert.Equal(idEnregistrement.ToString()[..8] + "…", vm.Lignes[0].EnregistrementAffiche);
            Assert.Equal(idEnregistrement.ToString(), vm.Lignes[0].InfobulleEnregistrement);
            Assert.True(vm.Lignes[0].ActionsVisibles);
            Assert.Null(service.FiltresDemandes[0]);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Changer_de_filtre_recharge_avec_le_statut_choisi()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var service = new FakeJournalConflitRepository();
            var vm = CreerVm(service);
            await AttendreChargementAsync(vm);

            vm.FiltreStatut = FiltreStatutConflit.Resolu;
            await AttendreChargementAsync(vm);

            Assert.Equal(StatutConflitApi.Resolu, service.FiltresDemandes[^1]);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task ResoudreCommand_change_le_statut_de_la_ligne_et_efface_lerreur()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var id = Guid.NewGuid();
            var service = new FakeJournalConflitRepository
            {
                Conflits = [new JournalConflitApiDto(id, "note", Guid.NewGuid(), StatutConflitApi.Detecte, DateTime.UtcNow, null)],
            };
            var vm = CreerVm(service);
            await AttendreChargementAsync(vm);
            var ligne = vm.Lignes[0];

            await vm.ResoudreCommand.ExecuteAsync(ligne);

            Assert.Equal((id, StatutConflitApi.Resolu), service.ChangementsDemandes[0]);
            Assert.Equal(StatutConflitApi.Resolu, ligne.Statut);
            Assert.False(ligne.ActionsVisibles);
            Assert.NotNull(ligne.ResoluLeAffiche);
            Assert.Null(vm.ErreurAction);
            Assert.Equal("Conflit marqué comme résolu.", vm.MessageSuccesAction);
            Assert.False(ligne.EstEnCours);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task IgnorerCommand_affiche_lerreur_du_serveur_en_cas_dechec()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var id = Guid.NewGuid();
            var service = new FakeJournalConflitRepository
            {
                Conflits = [new JournalConflitApiDto(id, "note", Guid.NewGuid(), StatutConflitApi.EnAnalyse, DateTime.UtcNow, null)],
                EchecChangementStatut = new AppelApiEchoueException("Vous n'avez pas la permission nécessaire pour cette action."),
            };
            var vm = CreerVm(service);
            await AttendreChargementAsync(vm);
            var ligne = vm.Lignes[0];

            await vm.IgnorerCommand.ExecuteAsync(ligne);

            Assert.Equal("Vous n'avez pas la permission nécessaire pour cette action.", vm.ErreurAction);
            Assert.Equal(StatutConflitApi.EnAnalyse, ligne.Statut);
            Assert.Null(vm.MessageSuccesAction);
            Assert.False(ligne.EstEnCours);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Refus métier (ex. conflit déjà résolu entre-temps par un
    /// autre poste) — distinct d'un échec réseau, RAPPORT.md §77 : avant ce
    /// correctif, le catch filtré n'interceptait que
    /// AppelApiEchoueException/HttpRequestException/TaskCanceledException,
    /// une DomainException levée par l'Api remontait donc non gérée.</summary>
    [Fact]
    public async Task IgnorerCommand_affiche_le_message_dune_erreur_metier()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var id = Guid.NewGuid();
            var service = new FakeJournalConflitRepository
            {
                Conflits = [new JournalConflitApiDto(id, "note", Guid.NewGuid(), StatutConflitApi.EnAnalyse, DateTime.UtcNow, null)],
                EchecChangementStatut = new DomainException("Ce conflit a déjà été résolu par un autre poste."),
            };
            var vm = CreerVm(service);
            await AttendreChargementAsync(vm);
            var ligne = vm.Lignes[0];

            await vm.IgnorerCommand.ExecuteAsync(ligne);

            Assert.Equal("Ce conflit a déjà été résolu par un autre poste.", vm.ErreurAction);
            Assert.Equal(StatutConflitApi.EnAnalyse, ligne.Statut);
            Assert.False(ligne.EstEnCours);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Constructeur_affiche_lerreur_du_serveur()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var service = new FakeJournalConflitRepository { EchecChargement = new AppelApiEchoueException("Session expirée.") };
            var vm = CreerVm(service);
            await AttendreChargementAsync(vm);

            Assert.Equal("Session expirée.", vm.ErreurChargement);
            Assert.Empty(vm.Lignes);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Constructeur_affiche_un_message_generique_en_cas_de_panne_reseau()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var service = new FakeJournalConflitRepository { EchecChargement = new System.Net.Http.HttpRequestException() };
            var vm = CreerVm(service);
            await AttendreChargementAsync(vm);

            Assert.Equal("Serveur injoignable — les conflits ne peuvent pas être consultés hors connexion.", vm.ErreurChargement);
            Assert.Empty(vm.Lignes);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task IgnorerCommand_affiche_un_message_generique_en_cas_de_panne_reseau()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var id = Guid.NewGuid();
            var service = new FakeJournalConflitRepository
            {
                Conflits = [new JournalConflitApiDto(id, "note", Guid.NewGuid(), StatutConflitApi.EnAnalyse, DateTime.UtcNow, null)],
                EchecChangementStatut = new System.Net.Http.HttpRequestException(),
            };
            var vm = CreerVm(service);
            await AttendreChargementAsync(vm);
            var ligne = vm.Lignes[0];

            await vm.IgnorerCommand.ExecuteAsync(ligne);

            Assert.Equal("Serveur injoignable — l'action n'a pas pu être enregistrée.", vm.ErreurAction);
            Assert.Equal(StatutConflitApi.EnAnalyse, ligne.Statut);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Theory]
    [InlineData(FiltreStatutConflit.Tous, null)]
    [InlineData(FiltreStatutConflit.Detecte, StatutConflitApi.Detecte)]
    [InlineData(FiltreStatutConflit.EnAnalyse, StatutConflitApi.EnAnalyse)]
    [InlineData(FiltreStatutConflit.Resolu, StatutConflitApi.Resolu)]
    [InlineData(FiltreStatutConflit.Ignore, StatutConflitApi.Ignore)]
    public async Task Changer_de_filtre_demande_le_bon_statut_api(FiltreStatutConflit filtre, StatutConflitApi? attendu)
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var service = new FakeJournalConflitRepository();
            var vm = CreerVm(service);
            await AttendreChargementAsync(vm);

            // FiltreStatutConflit.Tous est la valeur par défaut du constructeur :
            // l'affecter directement ne déclenche pas OnFiltreStatutChanged
            // (CommunityToolkit.Mvvm ne notifie que sur un changement réel de
            // valeur). On passe donc d'abord par un autre filtre avant de
            // revenir à celui attendu par le cas de test.
            vm.FiltreStatut = FiltreStatutConflit.Detecte;
            await AttendreChargementAsync(vm);

            vm.FiltreStatut = filtre;
            await AttendreChargementAsync(vm);

            Assert.Equal(attendu, service.FiltresDemandes[^1]);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Constructeur_refuse_sans_session_ouverte()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerVm(new FakeJournalConflitRepository());
            await AttendreChargementAsync(vm);

            Assert.Equal("Vous devez être connecté pour consulter les anomalies de synchronisation.", vm.ErreurChargement);
            Assert.Equal("Vous devez être connecté pour consulter la quarantaine.", vm.ErreurQuarantaine);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    private static async Task AttendreChargementQuarantaineAsync(AnomaliesSynchronisationViewModel vm)
    {
        for (var i = 0; i < 100 && vm.EstChargementQuarantaine; i++) await Task.Delay(10);
    }

    [Fact]
    public void Onglet_conflits_est_longlet_par_defaut()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerVm(new FakeJournalConflitRepository());

            Assert.True(vm.EstOngletConflits);
            Assert.False(vm.EstOngletQuarantaine);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Constructeur_charge_la_quarantaine_reelle()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var id = Guid.NewGuid();
            var idEnregistrement = Guid.NewGuid();
            var dateEnregistrement = new DateTime(2026, 9, 28, 10, 0, 0, DateTimeKind.Utc);
            var dateQuarantaine = new DateTime(2026, 9, 29, 8, 0, 0, DateTimeKind.Utc);
            var serviceQuarantaine = new FakeChangementsSortantsRepository
            {
                Elements = [new ElementQuarantaineDto(
                    id, "eleve", idEnregistrement, "Modification", dateEnregistrement, 5,
                    "42701: colonne inconnue", dateQuarantaine)],
            };
            var vm = CreerVm(new FakeJournalConflitRepository(), serviceQuarantaine);
            await AttendreChargementQuarantaineAsync(vm);

            Assert.Null(vm.ErreurQuarantaine);
            Assert.Single(vm.LignesQuarantaine);
            var ligne = vm.LignesQuarantaine[0];
            Assert.Equal("Élève", ligne.TableAffichee);
            Assert.Equal(idEnregistrement.ToString()[..8] + "…", ligne.EnregistrementAffiche);
            Assert.Equal(idEnregistrement.ToString(), ligne.InfobulleEnregistrement);
            Assert.Equal("Modification", ligne.TypeOperationAffiche);
            Assert.Equal(5, ligne.NbTentatives);
            Assert.Equal("42701: colonne inconnue", ligne.DerniereErreurAffichee);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>§225 : la colonne « Enregistrement » nomme l'élève dans les deux onglets ; l'infobulle donne le nom en entier puis
    /// l'identifiant. Si la lecture des noms échoue, les listes s'affichent quand même, avec les identifiants.</summary>
    [Fact]
    public async Task La_colonne_enregistrement_nomme_l_eleve_et_garde_l_identifiant_si_le_nom_manque()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var (photo, conflit) = (Guid.NewGuid(), Guid.NewGuid());
            var quarantaine = new FakeChangementsSortantsRepository
            {
                Elements = [new ElementQuarantaineDto(Guid.NewGuid(), "photoeleve", photo, "Creation", DateTime.UtcNow, 1,
                    "L'élève a déjà une photo : remplacez la photo existante plutôt que d'en ajouter une seconde.", DateTime.UtcNow)],
            };
            var conflits = new FakeJournalConflitRepository
            {
                Conflits = [new JournalConflitApiDto(Guid.NewGuid(), "note", conflit, StatutConflitApi.Detecte, DateTime.UtcNow, null)],
            };
            var libelles = new FauxLibelles { Noms = { [photo] = "Awa DIALLO", [conflit] = "Moussa TRAORÉ" } };

            var vm = CreerVm(conflits, quarantaine, libelles);
            await AttendreChargementAsync(vm);
            await AttendreChargementQuarantaineAsync(vm);

            var ligne = Assert.Single(vm.LignesQuarantaine);
            Assert.Equal(("Photo d'élève", "Awa DIALLO", $"Awa DIALLO\n{photo}"), (ligne.TableAffichee, ligne.EnregistrementAffiche, ligne.InfobulleEnregistrement));
            Assert.Equal("Moussa TRAORÉ", Assert.Single(vm.Lignes).EnregistrementAffiche);

            libelles.Echec = new InvalidOperationException("base du poste illisible");
            var sansNoms = CreerVm(conflits, quarantaine, libelles);
            await AttendreChargementAsync(sansNoms);
            await AttendreChargementQuarantaineAsync(sansNoms);

            Assert.Equal(((string?)null, (string?)null), (sansNoms.ErreurChargement, sansNoms.ErreurQuarantaine));
            Assert.Equal(photo.ToString()[..8] + "…", Assert.Single(sansNoms.LignesQuarantaine).EnregistrementAffiche);
            Assert.Equal(conflit.ToString(), Assert.Single(sansNoms.Lignes).InfobulleEnregistrement);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Constructeur_affiche_un_message_generique_pour_un_echec_de_quarantaine()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var serviceQuarantaine = new FakeChangementsSortantsRepository
            {
                EchecChargement = new InvalidOperationException("SQLite Error 26: 'file is not a database'."),
            };
            var vm = CreerVm(new FakeJournalConflitRepository(), serviceQuarantaine);
            await AttendreChargementQuarantaineAsync(vm);

            Assert.Equal(
                "Une erreur inattendue est survenue. Vos données locales restent en sécurité — réessayez dans quelques instants.",
                vm.ErreurQuarantaine);
            Assert.Empty(vm.LignesQuarantaine);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Un_echec_de_quarantaine_naffecte_pas_laffichage_des_conflits()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var serviceConflits = new FakeJournalConflitRepository
            {
                Conflits = [new JournalConflitApiDto(Guid.NewGuid(), "eleve", Guid.NewGuid(), StatutConflitApi.Detecte, DateTime.UtcNow, null)],
            };
            var serviceQuarantaine = new FakeChangementsSortantsRepository { EchecChargement = new InvalidOperationException() };
            var vm = CreerVm(serviceConflits, serviceQuarantaine);
            await AttendreChargementAsync(vm);
            await AttendreChargementQuarantaineAsync(vm);

            Assert.Null(vm.ErreurChargement);
            Assert.Single(vm.Lignes);
            Assert.NotNull(vm.ErreurQuarantaine);
            Assert.Empty(vm.LignesQuarantaine);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Travail 7c : l'administrateur renvoie la quarantaine ; un message dit combien sont reparties, un autre si le renvoi échoue.</summary>
    [Fact]
    public async Task Tout_renvoyer_remet_en_file_et_annonce_le_nombre_ou_lechec()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Admin", [CodesPermission.EtablissementModifier]);
            ElementQuarantaineDto Element() => new(Guid.NewGuid(), "echeancier", Guid.NewGuid(), "Creation", DateTime.UtcNow, 5, "Refus", DateTime.UtcNow);
            var service = new FakeChangementsSortantsRepository { Elements = [Element(), Element()] };
            var vm = CreerVm(new FakeJournalConflitRepository(), service);
            await AttendreChargementQuarantaineAsync(vm);

            Assert.True(vm.PeutRenvoyer);
            await vm.ToutRenvoyerCommand.ExecuteAsync(null);

            Assert.Equal(2, service.Renvoyes.Count);
            Assert.Equal("2 saisies renvoyées : elles partiront à la prochaine synchronisation.", vm.MessageQuarantaine);
            Assert.Empty(vm.LignesQuarantaine);

            service.Elements = [Element()];
            service.EchecRenvoi = new InvalidOperationException("SQLite Error 5: database is locked");
            var vm2 = CreerVm(new FakeJournalConflitRepository(), service);
            await AttendreChargementQuarantaineAsync(vm2);
            await vm2.RenvoyerCommand.ExecuteAsync(vm2.LignesQuarantaine[0]);

            Assert.Equal(AnomaliesSynchronisationViewModel.MessageEchecRenvoi, vm2.ErreurRenvoi);
            Assert.Null(vm2.MessageQuarantaine);
            Assert.Single(vm2.LignesQuarantaine);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Sans_droit_administrateur_rien_nest_renvoye()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Caisse", []);
            var service = new FakeChangementsSortantsRepository
            {
                Elements = [new(Guid.NewGuid(), "paiement", Guid.NewGuid(), "Creation", DateTime.UtcNow, 5, "Refus", DateTime.UtcNow)],
            };
            var vm = CreerVm(new FakeJournalConflitRepository(), service);
            await AttendreChargementQuarantaineAsync(vm);

            Assert.False(vm.PeutRenvoyer);
            await vm.ToutRenvoyerCommand.ExecuteAsync(null);
            Assert.Empty(service.Renvoyes);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>§225 : de 1500 à 700 px, la quarantaine montre le nom (un nom long est coupé par « … », en entier dans l'infobulle)
    /// et le bouton « Renvoyer » reste dans l'écran. Captures dans CAPTURES_ELEVE si posée.</summary>
    [AvaloniaTheory]
    [InlineData(1500)]
    [InlineData(1280)]
    [InlineData(1100)]
    [InlineData(700)]
    public async Task La_quarantaine_nommee_tient_a_chaque_largeur(double largeur)
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", [CodesPermission.EtablissementModifier]);
            var (photo, inscription) = (Guid.NewGuid(), Guid.NewGuid());
            var quarantaine = new FakeChangementsSortantsRepository
            {
                Elements =
                [
                    new ElementQuarantaineDto(Guid.NewGuid(), "photoeleve", photo, "Creation", DateTime.UtcNow, 1,
                        "L'élève a déjà une photo : remplacez la photo existante plutôt que d'en ajouter une seconde.", DateTime.UtcNow),
                    new ElementQuarantaineDto(Guid.NewGuid(), "inscription", inscription, "Modification", DateTime.UtcNow, 1,
                        "Marie-Christine KOUASSI N'GORAN-BROU : la classe 4e B est complète (40 / 40). Le changement de classe n'a pas été envoyé : ouvrez sa fiche et choisissez une autre classe.", DateTime.UtcNow),
                    new ElementQuarantaineDto(Guid.NewGuid(), "cartescolaire", Guid.NewGuid(), "Modification", DateTime.UtcNow, 3,
                        "La carte n° 2026-0412 n'est plus valable : elle ne peut plus changer de statut.", DateTime.UtcNow),
                ],
            };
            var libelles = new FauxLibelles { Noms = { [photo] = "Awa DIALLO", [inscription] = "Marie-Christine KOUASSI N'GORAN-BROU" } };
            var vm = CreerVm(new FakeJournalConflitRepository(), quarantaine, libelles);
            await AttendreChargementAsync(vm);
            await AttendreChargementQuarantaineAsync(vm);
            vm.OngletActif = OngletAnomalies.Quarantaine;
            // La vue crée aussi son propre modèle (XAML) : il lit la configuration du poste, et sans session il ne lit ni la base ni le serveur.
            GenieSoft.Client.Tests.Services.ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
            SessionUtilisateur.Fermer();

            var vue = new GenieSoft.Client.Views.AnomaliesSynchronisationView { DataContext = vm };
            var fenetre = new Window { Width = largeur, Height = 900, Content = vue };
            fenetre.Show();
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            var image = fenetre.CaptureRenderedFrame();

            foreach (var nom in new[] { "Awa DIALLO", "Marie-Christine KOUASSI N'GORAN-BROU" })
                Assert.Contains(vue.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == nom && t.IsEffectivelyVisible);
            var renvoyer = vue.GetVisualDescendants().OfType<Button>().Where(b => ReferenceEquals(b.Command, vm.RenvoyerCommand)).ToList();
            Assert.Equal(3, renvoyer.Count);
            foreach (var bouton in renvoyer)
            {
                var droite = bouton.TranslatePoint(new Point(bouton.Bounds.Width, 0), fenetre)!.Value.X;
                Assert.True(bouton.IsEffectivelyVisible && droite <= largeur + 0.5, $"« Renvoyer » sort de l'écran à {largeur} px ({droite:0} > {largeur}).");
            }

            var dossier = Environment.GetEnvironmentVariable("CAPTURES_ELEVE");
            if (!string.IsNullOrEmpty(dossier))
            {
                Directory.CreateDirectory(dossier);
                image!.Save(Path.Combine(dossier, $"anomalies-quarantaine-{largeur:0}.png"));
            }
            fenetre.Close();
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
}
