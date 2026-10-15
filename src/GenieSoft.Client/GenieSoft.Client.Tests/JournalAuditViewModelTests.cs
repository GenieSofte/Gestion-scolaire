using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.JournalAudit;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Page « Journal d'audit » (RAPPORT.md §102, lot 1C) : recherche et filtres RÉELS, tri, pagination, états (chargement, vide, erreur, accès refusé), libellés lisibles, retour.
/// Avant : une recherche liée à rien, un bouton « Filtrer » sans commande, trois pastilles figées et trois compteurs contradictoires.</summary>
[Collection("État applicatif statique séquentiel")]
public class JournalAuditViewModelTests : IDisposable
{
    public JournalAuditViewModelTests()
    {
        SessionUtilisateur.Fermer();
        ContexteParametres.OngletInitial = null;
    }

    public void Dispose()
    {
        SessionUtilisateur.Fermer();
        ContexteParametres.OngletInitial = null;
    }

    private sealed class FauxJournal : IJournalAuditRepository
    {
        public List<JournalAuditEntreeApiDto> Entrees { get; set; } = [];

        /// <summary>Total renvoyé ; -1 = le nombre d'entrées.</summary>
        public int Total { get; set; } = -1;

        public Exception? Echec { get; set; }

        public OptionsFiltreJournal Options { get; set; } = new([], [], []);

        public List<(FiltreJournal Filtre, int Page, int Taille)> Appels { get; } = [];

        public int AppelsOptions { get; private set; }

        /// <summary>Permet à un test de retenir une lecture (pour vérifier qu'un résultat périmé est ignoré).</summary>
        public Func<FiltreJournal, int, Task>? Avant { get; set; }

        public Task<IReadOnlyList<JournalAuditEntreeApiDto>> ObtenirJournalAuditAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<JournalAuditEntreeApiDto>>(Entrees);

        public async Task<PageJournal> ObtenirPageAsync(FiltreJournal filtre, int page, int taillePage, CancellationToken ct)
        {
            Appels.Add((filtre, page, taillePage));
            var entrees = Entrees.ToList();
            if (Avant is not null)
            {
                await Avant(filtre, page);
            }

            if (Echec is not null)
            {
                throw Echec;
            }

            return new PageJournal(entrees, Total >= 0 ? Total : entrees.Count, page, taillePage);
        }

        public Task<OptionsFiltreJournal> ObtenirOptionsFiltreAsync(CancellationToken ct)
        {
            AppelsOptions++;
            if (Echec is not null)
            {
                throw Echec;
            }

            return Task.FromResult(Options);
        }
    }

    private static void OuvrirSession(params string[] permissions) =>
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", permissions);

    private static void OuvrirSessionAdministrateur() => OuvrirSession(CodesPermission.JournalAuditConsulter);

    private static JournalAuditEntreeApiDto Entree(string auteur = "Aminata Souleymane", string action = "modification", string module = "frais", string entite = "GrilleTarifaire",
        string? anciennes = null, string? nouvelles = null, DateTime? quand = null) =>
        new(Guid.NewGuid(), quand ?? DateTime.UtcNow, auteur, action, module, entite, Guid.NewGuid(), anciennes, nouvelles);

    private static async Task AttendreAsync(Func<bool> condition)
    {
        for (var i = 0; i < 300 && !condition(); i++) await Task.Delay(10);
    }

    private static async Task<JournalAuditViewModel> OuvrirAsync(FauxJournal journal)
    {
        var vm = new JournalAuditViewModel(journal);
        await AttendreAsync(() => !vm.EstChargement);
        return vm;
    }

    // ---------- Chargement et libellés ----------

    [Fact]
    public async Task Le_premier_affichage_lit_la_premiere_page_et_affiche_des_libelles_lisibles()
    {
        OuvrirSessionAdministrateur();
        var journal = new FauxJournal
        {
            Entrees =
            [
                Entree("Aminata Souleymane", "modification", "frais", "GrilleTarifaire",
                    "Type=Scolarité;Periode=Annuel;Niveau=6ème;Montant=45000", "Type=Scolarité;Periode=Annuel;Niveau=6ème;Montant=50000"),
                Entree("Moussa Traoré", "changement_mot_de_passe", "utilisateur", "Utilisateur", null, "Utilisateur=mtraore"),
            ],
        };

        var vm = await OuvrirAsync(journal);

        Assert.Null(vm.ErreurChargement);
        Assert.False(vm.AccesRefuse);
        Assert.Equal(2, vm.Entrees.Count);
        Assert.Equal((1, 1, 50), (journal.Appels.Count, journal.Appels[0].Page, journal.Appels[0].Taille));

        var premiere = vm.Entrees[0];
        Assert.Equal("Aminata Souleymane", premiere.Nom);
        Assert.Equal("AS", premiere.Initiales);
        Assert.Equal("Modification", premiere.Action);
        Assert.Equal("Frais de scolarité", premiere.Module);
        Assert.Equal("Tarif", premiere.Entite);
        Assert.Contains($"Montant : {MontantsFcfa.Formater(45000m)} → {MontantsFcfa.Formater(50000m)}", premiere.Detail);
        Assert.StartsWith("Aujourd'hui", premiere.Horodatage);

        var deuxieme = vm.Entrees[1];
        Assert.Equal("Mot de passe changé", deuxieme.Action);
        Assert.Equal("Utilisateurs", deuxieme.Module);
        Assert.Equal("Compte : mtraore", deuxieme.Detail);
    }

    [Fact]
    public async Task Le_badge_d_action_a_la_couleur_de_la_nature_de_l_action()
    {
        OuvrirSessionAdministrateur();
        var journal = new FauxJournal { Entrees = [Entree(action: "creation"), Entree(action: "archivage"), Entree(action: "modification"), Entree(action: "code_inconnu")] };

        var vm = await OuvrirAsync(journal);

        Assert.True(vm.Entrees[0].EstSuccess);
        Assert.True(vm.Entrees[1].EstWarn);
        Assert.True(vm.Entrees[2].EstInfo);
        Assert.True(vm.Entrees[3].EstNeutral);
        Assert.Equal("Code inconnu", vm.Entrees[3].Action);
    }

    [Fact]
    public async Task Un_seul_compteur_exact_remplace_les_trois_compteurs_contradictoires()
    {
        OuvrirSessionAdministrateur();
        var vm = await OuvrirAsync(new FauxJournal { Entrees = [Entree(), Entree(), Entree()] });

        Assert.Equal(3, vm.Total);
        Assert.Equal("3 entrées", vm.LibelleTotal);
        Assert.Equal("1–3 sur 3 entrées", vm.ResumeResultats);
    }

    [Fact]
    public async Task Une_seule_entree_s_ecrit_au_singulier()
    {
        OuvrirSessionAdministrateur();
        var vm = await OuvrirAsync(new FauxJournal { Entrees = [Entree()] });

        Assert.Equal("1 entrée", vm.LibelleTotal);
    }

    [Fact]
    public async Task Les_listes_de_filtres_ne_proposent_que_ce_que_le_journal_contient_avec_des_libelles_lisibles()
    {
        OuvrirSessionAdministrateur();
        var auteur = Guid.NewGuid();
        var journal = new FauxJournal
        {
            Entrees = [Entree()],
            Options = new OptionsFiltreJournal([new AuteurJournal(auteur, "Moussa Traoré")], ["frais", "utilisateur"], ["creation", "changement_mot_de_passe"]),
        };

        var vm = await OuvrirAsync(journal);

        Assert.Equal(["Tous les utilisateurs", "Moussa Traoré"], vm.ChoixAuteurs.Select(c => c.Libelle));
        Assert.Equal(["Tous les modules", "Frais de scolarité", "Utilisateurs"], vm.ChoixModules.Select(c => c.Libelle));
        Assert.Equal(["Toutes les actions", "Création", "Mot de passe changé"], vm.ChoixActions.Select(c => c.Libelle));
        Assert.Equal(auteur.ToString(), vm.ChoixAuteurs[1].Valeur);
        Assert.Null(vm.ModuleChoisi!.Valeur);
        Assert.Equal(1, journal.AppelsOptions);
    }

    // ---------- Accès et erreurs ----------

    [Fact]
    public async Task Sans_session_ouverte_rien_n_est_lu_et_le_message_est_dedie()
    {
        var journal = new FauxJournal { Entrees = [Entree()] };

        var vm = await OuvrirAsync(journal);

        Assert.True(vm.AccesRefuse);
        Assert.Equal("Vous devez être connecté pour consulter le journal d'audit.", vm.MessageAcces);
        Assert.Empty(journal.Appels);
        Assert.False(vm.AfficherContenu);
    }

    [Fact]
    public async Task Sans_le_droit_de_consulter_rien_n_est_lu_et_le_message_dit_pourquoi()
    {
        OuvrirSession(CodesPermission.EtablissementModifier);
        var journal = new FauxJournal { Entrees = [Entree()] };

        var vm = await OuvrirAsync(journal);

        Assert.True(vm.AccesRefuse);
        Assert.Equal("Le journal d'audit est réservé aux administrateurs.", vm.MessageAcces);
        Assert.Empty(journal.Appels);
        Assert.Equal(0, journal.AppelsOptions);
        Assert.Empty(vm.Entrees);
    }

    [Fact]
    public async Task Une_erreur_technique_donne_le_message_du_journal_jamais_le_texte_de_l_exception()
    {
        OuvrirSessionAdministrateur();
        var journal = new FauxJournal { Echec = new InvalidOperationException("SQLite Error 14: 'unable to open database file'") };

        var vm = await OuvrirAsync(journal);

        Assert.Equal("Le journal n'a pas pu être chargé. Vos données restent sur ce poste ; réessayez.", vm.ErreurChargement);
        Assert.DoesNotContain("SQLite", vm.ErreurChargement);
        Assert.True(vm.AUneErreur);
        Assert.False(vm.AfficherContenu);
        Assert.Empty(vm.Entrees);
    }

    [Fact]
    public async Task Un_message_de_regle_metier_est_affiche_tel_quel()
    {
        OuvrirSessionAdministrateur();
        var journal = new FauxJournal { Echec = new DomainException("Le journal d'audit est réservé aux administrateurs.") };

        var vm = await OuvrirAsync(journal);

        Assert.Equal("Le journal d'audit est réservé aux administrateurs.", vm.ErreurChargement);
    }

    [Fact]
    public async Task Reessayer_apres_une_erreur_recharge_et_efface_le_message()
    {
        OuvrirSessionAdministrateur();
        var journal = new FauxJournal { Echec = new InvalidOperationException("panne"), Entrees = [Entree()] };
        var vm = await OuvrirAsync(journal);
        Assert.True(vm.AUneErreur);

        journal.Echec = null;
        await vm.ReessayerCommand.ExecuteAsync(null);

        Assert.Null(vm.ErreurChargement);
        Assert.True(vm.AfficherContenu);
        Assert.Single(vm.Entrees);
    }

    // ---------- États vides ----------

    [Fact]
    public async Task Un_journal_vide_se_dit_sans_parler_de_criteres()
    {
        OuvrirSessionAdministrateur();
        var vm = await OuvrirAsync(new FauxJournal());

        Assert.True(vm.EstVide);
        Assert.False(vm.ARestreint);
        Assert.Equal("Aucune entrée pour le moment.", vm.ResumeResultats);
        Assert.StartsWith("Le journal est vide", vm.MessageVide);
    }

    [Fact]
    public async Task Aucun_resultat_avec_un_filtre_dit_qu_aucune_entree_ne_correspond()
    {
        OuvrirSessionAdministrateur();
        var journal = new FauxJournal { Options = new OptionsFiltreJournal([], ["frais"], []) };
        var vm = await OuvrirAsync(journal);

        vm.ModuleChoisi = vm.ChoixModules.Single(c => c.Valeur == "frais");
        await AttendreAsync(() => !vm.EstChargement && journal.Appels.Count >= 2);

        Assert.True(vm.EstVide);
        Assert.True(vm.ARestreint);
        Assert.Equal("Aucune entrée ne correspond à ces critères.", vm.ResumeResultats);
        Assert.StartsWith("Aucune entrée ne correspond", vm.MessageVide);
    }

    // ---------- Filtres ----------

    [Fact]
    public async Task Choisir_un_module_relit_le_journal_avec_ce_module_et_affiche_une_pastille_active()
    {
        OuvrirSessionAdministrateur();
        var journal = new FauxJournal { Entrees = [Entree()], Options = new OptionsFiltreJournal([], ["frais", "utilisateur"], []) };
        var vm = await OuvrirAsync(journal);

        vm.ModuleChoisi = vm.ChoixModules.Single(c => c.Valeur == "frais");
        await AttendreAsync(() => !vm.EstChargement && journal.Appels.Count >= 2);

        Assert.Equal("frais", journal.Appels[^1].Filtre.Module);
        Assert.Equal(1, journal.Appels[^1].Page);
        Assert.True(vm.ARestreint);
        Assert.Equal(["Module : Frais de scolarité"], vm.FiltresActifs.Select(f => f.Libelle));
        Assert.True(vm.AFiltresActifs);
    }

    [Fact]
    public async Task Choisir_un_utilisateur_et_une_action_les_transmet_au_service()
    {
        OuvrirSessionAdministrateur();
        var auteur = Guid.NewGuid();
        var journal = new FauxJournal
        {
            Entrees = [Entree()],
            Options = new OptionsFiltreJournal([new AuteurJournal(auteur, "Moussa Traoré")], [], ["creation"]),
        };
        var vm = await OuvrirAsync(journal);

        vm.AuteurChoisi = vm.ChoixAuteurs[1];
        await AttendreAsync(() => !vm.EstChargement && journal.Appels.Count >= 2);
        vm.ActionChoisie = vm.ChoixActions[1];
        await AttendreAsync(() => !vm.EstChargement && journal.Appels.Count >= 3);

        var dernier = journal.Appels[^1].Filtre;
        Assert.Equal(auteur, dernier.UtilisateurId);
        Assert.Equal("creation", dernier.Action);
        Assert.Equal(["Utilisateur : Moussa Traoré", "Action : Création"], vm.FiltresActifs.Select(f => f.Libelle));
    }

    [Theory]
    [InlineData("aujourdhui", 0)]
    [InlineData("7j", 6)]
    [InlineData("30j", 29)]
    public async Task La_periode_devient_un_debut_a_minuit_heure_locale(string valeur, int joursAvant)
    {
        OuvrirSessionAdministrateur();
        var journal = new FauxJournal { Entrees = [Entree()] };
        var vm = await OuvrirAsync(journal);

        vm.PeriodeChoisie = vm.ChoixPeriodes.Single(c => c.Valeur == valeur);
        await AttendreAsync(() => !vm.EstChargement && journal.Appels.Count >= 2);

        var attendu = DateTime.Today.AddDays(-joursAvant).ToUniversalTime();
        Assert.Equal(attendu, journal.Appels[^1].Filtre.DebutUtc);
        Assert.Null(journal.Appels[^1].Filtre.FinUtc);
    }

    [Fact]
    public async Task Toutes_les_dates_ne_posent_aucune_borne()
    {
        OuvrirSessionAdministrateur();
        var journal = new FauxJournal { Entrees = [Entree()] };
        await OuvrirAsync(journal);

        Assert.Null(journal.Appels[0].Filtre.DebutUtc);
        Assert.False(journal.Appels[0].Filtre.ARestreint);
    }

    [Fact]
    public async Task La_croix_d_une_pastille_retire_ce_filtre_et_relit()
    {
        OuvrirSessionAdministrateur();
        var journal = new FauxJournal { Entrees = [Entree()], Options = new OptionsFiltreJournal([], ["frais"], ["creation"]) };
        var vm = await OuvrirAsync(journal);
        vm.ModuleChoisi = vm.ChoixModules.Single(c => c.Valeur == "frais");
        await AttendreAsync(() => !vm.EstChargement && journal.Appels.Count >= 2);
        vm.ActionChoisie = vm.ChoixActions.Single(c => c.Valeur == "creation");
        await AttendreAsync(() => !vm.EstChargement && journal.Appels.Count >= 3);
        Assert.Equal(2, vm.FiltresActifs.Count);

        await vm.RetirerFiltreCommand.ExecuteAsync("module");

        Assert.Null(vm.ModuleChoisi!.Valeur);
        Assert.Equal("creation", vm.ActionChoisie!.Valeur);
        Assert.Null(journal.Appels[^1].Filtre.Module);
        Assert.Equal("creation", journal.Appels[^1].Filtre.Action);
        Assert.Equal(["Action : Création"], vm.FiltresActifs.Select(f => f.Libelle));
    }

    [Fact]
    public async Task Reinitialiser_les_filtres_les_efface_tous_et_ne_relit_qu_une_fois()
    {
        OuvrirSessionAdministrateur();
        var journal = new FauxJournal { Entrees = [Entree()], Options = new OptionsFiltreJournal([], ["frais"], ["creation"]) };
        var vm = await OuvrirAsync(journal);
        vm.ModuleChoisi = vm.ChoixModules.Single(c => c.Valeur == "frais");
        await AttendreAsync(() => !vm.EstChargement && journal.Appels.Count >= 2);
        vm.PeriodeChoisie = vm.ChoixPeriodes[2];
        await AttendreAsync(() => !vm.EstChargement && journal.Appels.Count >= 3);
        var avant = journal.Appels.Count;

        await vm.ReinitialiserFiltresCommand.ExecuteAsync(null);

        Assert.Equal(avant + 1, journal.Appels.Count);
        Assert.False(journal.Appels[^1].Filtre.ARestreint);
        Assert.Empty(vm.FiltresActifs);
        Assert.False(vm.ARestreint);
        Assert.Equal(string.Empty, vm.TermeRecherche);
    }

    // ---------- Recherche ----------

    [Fact]
    public async Task La_recherche_part_apres_une_pause_dans_la_frappe_et_une_seule_fois()
    {
        OuvrirSessionAdministrateur();
        var journal = new FauxJournal { Entrees = [Entree()] };
        var vm = await OuvrirAsync(journal);
        var avant = journal.Appels.Count;

        vm.TermeRecherche = "m";
        vm.TermeRecherche = "mo";
        vm.TermeRecherche = "mot de passe";
        Assert.Equal(avant, journal.Appels.Count);

        await AttendreAsync(() => journal.Appels.Count > avant);
        await Task.Delay(600);

        Assert.Equal(avant + 1, journal.Appels.Count);
        Assert.Equal("mot de passe", journal.Appels[^1].Filtre.Texte);
        Assert.Equal(1, journal.Appels[^1].Page);
        Assert.Equal(["Recherche : « mot de passe »"], vm.FiltresActifs.Select(f => f.Libelle));
    }

    [Fact]
    public async Task Une_recherche_faite_d_espaces_ne_restreint_rien()
    {
        OuvrirSessionAdministrateur();
        var journal = new FauxJournal { Entrees = [Entree()] };
        var vm = await OuvrirAsync(journal);
        var avant = journal.Appels.Count;

        vm.TermeRecherche = "   ";
        await AttendreAsync(() => journal.Appels.Count > avant);
        await AttendreAsync(() => !vm.EstChargement);

        Assert.Null(journal.Appels[^1].Filtre.Texte);
        Assert.False(vm.ARestreint);
    }

    // ---------- Tri ----------

    [Fact]
    public async Task Le_tri_par_date_bascule_entre_recent_d_abord_et_ancien_d_abord()
    {
        OuvrirSessionAdministrateur();
        var journal = new FauxJournal { Entrees = [Entree()] };
        var vm = await OuvrirAsync(journal);
        Assert.True(vm.TriEstDateDecroissante);
        Assert.True(journal.Appels[0].Filtre.PlusRecentDabord);

        await vm.TrierParDateCommand.ExecuteAsync(null);

        Assert.True(vm.TriEstDateCroissante);
        Assert.False(journal.Appels[^1].Filtre.PlusRecentDabord);
        Assert.False(journal.Appels[^1].Filtre.TriParUtilisateur);

        await vm.TrierParDateCommand.ExecuteAsync(null);

        Assert.True(vm.TriEstDateDecroissante);
        Assert.True(journal.Appels[^1].Filtre.PlusRecentDabord);
    }

    [Fact]
    public async Task Le_tri_par_utilisateur_est_transmis_au_service()
    {
        OuvrirSessionAdministrateur();
        var journal = new FauxJournal { Entrees = [Entree()] };
        var vm = await OuvrirAsync(journal);

        await vm.TrierParUtilisateurCommand.ExecuteAsync(null);

        Assert.True(vm.TriEstUtilisateur);
        Assert.True(journal.Appels[^1].Filtre.TriParUtilisateur);
    }

    // ---------- Pagination ----------

    [Fact]
    public async Task La_pagination_calcule_les_pages_et_navigue()
    {
        OuvrirSessionAdministrateur();
        var journal = new FauxJournal { Entrees = [Entree()], Total = 120 };
        var vm = await OuvrirAsync(journal);

        Assert.Equal(3, vm.TotalPages);
        Assert.True(vm.AfficherPagination);
        Assert.Equal("1–50 sur 120 entrées", vm.ResumeResultats);
        Assert.False(vm.PeutPagePrecedente);
        Assert.True(vm.PeutPageSuivante);

        await vm.PageSuivanteCommand.ExecuteAsync(null);
        Assert.Equal(2, vm.PageCourante);
        Assert.Equal(2, journal.Appels[^1].Page);
        Assert.Equal("51–100 sur 120 entrées", vm.ResumeResultats);

        await vm.PageSuivanteCommand.ExecuteAsync(null);
        Assert.Equal("101–120 sur 120 entrées", vm.ResumeResultats);
        Assert.False(vm.PeutPageSuivante);

        await vm.PagePrecedenteCommand.ExecuteAsync(null);
        Assert.Equal(2, vm.PageCourante);
    }

    [Fact]
    public async Task Une_seule_page_n_affiche_pas_de_pagination()
    {
        OuvrirSessionAdministrateur();
        var vm = await OuvrirAsync(new FauxJournal { Entrees = [Entree(), Entree()] });

        Assert.False(vm.AfficherPagination);
    }

    [Fact]
    public async Task Changer_de_filtre_revient_a_la_premiere_page()
    {
        OuvrirSessionAdministrateur();
        var journal = new FauxJournal { Entrees = [Entree()], Total = 120, Options = new OptionsFiltreJournal([], ["frais"], []) };
        var vm = await OuvrirAsync(journal);
        await vm.PageSuivanteCommand.ExecuteAsync(null);
        Assert.Equal(2, vm.PageCourante);

        vm.ModuleChoisi = vm.ChoixModules.Single(c => c.Valeur == "frais");
        await AttendreAsync(() => !vm.EstChargement && journal.Appels.Count >= 3);

        Assert.Equal(1, journal.Appels[^1].Page);
    }

    // ---------- Concurrence ----------

    [Fact]
    public async Task Le_resultat_d_une_lecture_perimee_est_ignore()
    {
        OuvrirSessionAdministrateur();
        var journal = new FauxJournal { Entrees = [Entree("Premier")], Options = new OptionsFiltreJournal([], ["frais"], []) };
        var vm = await OuvrirAsync(journal);

        // La première lecture (module « frais ») est retenue ; une seconde (« tous les modules ») démarre et se termine avant.
        var liberer = new TaskCompletionSource();
        journal.Avant = (filtre, _) => filtre.Module == "frais" ? liberer.Task : Task.CompletedTask;
        journal.Entrees = [Entree("Lente")];
        vm.ModuleChoisi = vm.ChoixModules.Single(c => c.Valeur == "frais");

        journal.Entrees = [Entree("Rapide")];
        vm.ModuleChoisi = vm.ChoixModules[0];
        await AttendreAsync(() => vm.Entrees.Count == 1 && vm.Entrees[0].Nom == "Rapide");

        liberer.SetResult();
        await Task.Delay(100);

        Assert.Equal("Rapide", vm.Entrees[0].Nom);
        Assert.False(vm.EstChargement);
    }

    // ---------- Navigation ----------

    [Fact]
    public async Task Retour_rouvre_l_onglet_compte_et_securite_des_parametres()
    {
        OuvrirSessionAdministrateur();
        var vm = await OuvrirAsync(new FauxJournal { Entrees = [Entree()] });
        string? cle = null;
        vm.NavigationDemandee += (_, c) => cle = c;

        vm.RetourCommand.Execute(null);

        Assert.Equal("parametres", cle);
        Assert.Equal("securite", ContexteParametres.OngletInitial);
    }

    [Fact]
    public async Task Le_mode_compact_remplace_le_tableau_par_des_cartes()
    {
        OuvrirSessionAdministrateur();
        var vm = await OuvrirAsync(new FauxJournal { Entrees = [Entree()] });
        Assert.True(vm.AfficherTableau);

        vm.EstCompact = true;

        Assert.False(vm.AfficherTableau);
    }

    // ---------- Lecture seule ----------

    [Fact]
    public void Le_journal_n_expose_aucune_action_de_modification_ni_d_export()
    {
        var commandes = typeof(JournalAuditViewModel).GetProperties().Where(p => p.Name.EndsWith("Command", StringComparison.Ordinal)).Select(p => p.Name).ToList();

        Assert.DoesNotContain(commandes, c => c.Contains("Exporter", StringComparison.OrdinalIgnoreCase) || c.Contains("Supprimer", StringComparison.OrdinalIgnoreCase)
            || c.Contains("Modifier", StringComparison.OrdinalIgnoreCase) || c.Contains("Purger", StringComparison.OrdinalIgnoreCase));
    }
}
