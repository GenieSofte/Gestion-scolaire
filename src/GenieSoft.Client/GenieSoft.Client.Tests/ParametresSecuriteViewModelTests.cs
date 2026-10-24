using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Onglet « Compte et sécurité » de Paramètres (RAPPORT.md §102) : quatre blocs — mon compte, mot de passe, postes, aperçu du journal — assemblés par
/// <see cref="ParametresSecuriteViewModel"/>. Les ViewModels sont testés avec des doublures ; les services locaux le sont par ailleurs (<c>ServicesSecuriteTests</c>).</summary>
[Collection("État applicatif statique séquentiel")]
public class ParametresSecuriteViewModelTests : IDisposable
{
    public ParametresSecuriteViewModelTests()
    {
        SessionUtilisateur.Fermer();
        ContexteParametres.OngletInitial = null;
    }

    public void Dispose()
    {
        SessionUtilisateur.Fermer();
        ContexteParametres.OngletInitial = null;
    }

    private const string Ancien = "AncienSecret-77";
    private const string Nouveau = "Cartable-Bleu-2026";

    // ---------- Doublures ----------

    private sealed class FauxUtilisateurs : IUtilisateurRepository
    {
        public ChangerMotDePasseApiRequest? DerniereDemande { get; private set; }
        public int Appels { get; private set; }
        public Exception? Echec { get; set; }
        public TaskCompletionSource? Retenir { get; set; }

        public Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<CreerUtilisateurResultat> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<string> ReinitialiserMotDePasseAsync(Guid utilisateurId, string motDePasseAdministrateur, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifAsync(Guid utilisateurId, bool actif, CancellationToken ct) => throw new NotSupportedException();
        public Task AssignerRoleAsync(Guid utilisateurId, Guid roleId, CancellationToken ct) => throw new NotSupportedException();

        public async Task ChangerMonMotDePasseAsync(ChangerMotDePasseApiRequest requete, CancellationToken ct)
        {
            Appels++;
            DerniereDemande = requete;
            if (Retenir is not null) await Retenir.Task;
            if (Echec is not null) throw Echec;
        }
    }

    private sealed class FauxAppareils : IAppareilRepository
    {
        public List<AppareilApiDto> Postes { get; set; } = [];
        public Exception? Echec { get; set; }
        public int Appels { get; private set; }
        public TimeSpan Delai { get; set; }

        public async Task<IReadOnlyList<AppareilApiDto>> ObtenirAppareilsAsync(CancellationToken ct)
        {
            Appels++;
            if (Delai > TimeSpan.Zero) await Task.Delay(Delai, ct);
            if (Echec is not null) throw Echec;
            return Postes.ToList();
        }
    }

    private sealed class FauxMonCompte : IServiceMonCompte
    {
        public ProfilCompte? Profil { get; set; }
        public Exception? Echec { get; set; }

        public Task<ProfilCompte?> ObtenirAsync(CancellationToken ct) => Echec is not null ? throw Echec : Task.FromResult(Profil);
    }

    private sealed class FauxJournal : IJournalAuditRepository
    {
        public List<JournalAuditEntreeApiDto> Entrees { get; set; } = [];
        public Exception? Echec { get; set; }
        public int AppelsPage { get; private set; }
        public int DerniereTaille { get; private set; }

        public Task<IReadOnlyList<JournalAuditEntreeApiDto>> ObtenirJournalAuditAsync(CancellationToken ct) => throw new NotSupportedException();

        public Task<PageJournal> ObtenirPageAsync(FiltreJournal filtre, int page, int taillePage, CancellationToken ct)
        {
            AppelsPage++;
            DerniereTaille = taillePage;
            if (Echec is not null) throw Echec;
            return Task.FromResult(new PageJournal(Entrees.Take(taillePage).ToList(), Entrees.Count, page, taillePage));
        }

        public Task<OptionsFiltreJournal> ObtenirOptionsFiltreAsync(CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>Une modale déjà ouverte : le service réel lève alors une InvalidOperationException.</summary>
    private sealed class ModaleDejaOuverte : IServiceModal
    {
        public object? ModalActif => new object();

        public Task<TResult?> OuvrirAsync<TResult>(ModalViewModelBase<TResult> viewModel) => throw new InvalidOperationException("Une modal est déjà active.");

        public Task<bool> ConfirmerAsync(string titre, string message, Func<CancellationToken, Task> actionSiConfirme,
            string texteConfirmer = "Confirmer", string texteAnnuler = "Annuler", bool destructif = false)
            => throw new InvalidOperationException("Une modal est déjà active.");
    }

    private static async Task AttendreAsync(Func<bool> condition)
    {
        for (var i = 0; i < 300 && !condition(); i++) await Task.Delay(10);
    }

    private static (ChangementMotDePasseViewModel Vm, FauxUtilisateurs Service, FauxModaleScriptee Modale) CreerMotDePasse(bool confirme = true, string? identifiant = "mtraore")
    {
        var service = new FauxUtilisateurs();
        var modale = new FauxModaleScriptee { ReponseConfirmation = confirme };
        return (new ChangementMotDePasseViewModel(service, modale) { Identifiant = identifiant }, service, modale);
    }

    private static void Saisir(ChangementMotDePasseViewModel vm, string actuel = Ancien, string nouveau = Nouveau, string? confirmation = null)
    {
        vm.MotDePasseActuel = actuel;
        vm.NouveauMotDePasse = nouveau;
        vm.ConfirmationNouveauMotDePasse = confirmation ?? nouveau;
    }

    // ====================================================================================================
    // Mot de passe
    // ====================================================================================================

    [Fact]
    public async Task Des_champs_vides_donnent_une_erreur_par_champ_sans_ouvrir_de_modale_ni_appeler_le_service()
    {
        var (vm, service, modale) = CreerMotDePasse();

        await vm.ChangerCommand.ExecuteAsync(null);

        Assert.Equal("Saisissez votre mot de passe actuel.", vm.MotDePasseActuelErreur);
        Assert.Equal("Saisissez un nouveau mot de passe.", vm.NouveauMotDePasseErreur);
        Assert.Null(vm.ConfirmationNouveauMotDePasseErreur);
        Assert.Empty(modale.Confirmations);
        Assert.Equal(0, service.Appels);
        Assert.Null(vm.MessageSucces);
        Assert.Null(vm.MessageErreur);
    }

    [Fact]
    public async Task Un_nouveau_mot_de_passe_trop_court_dit_sa_longueur_et_la_confirmation_n_est_pas_jugee()
    {
        var (vm, service, _) = CreerMotDePasse();
        Saisir(vm, nouveau: "court", confirmation: "autre");

        await vm.ChangerCommand.ExecuteAsync(null);

        Assert.Equal("Le nouveau mot de passe doit contenir au moins 12 caractères (il en a 5).", vm.NouveauMotDePasseErreur);
        Assert.Null(vm.ConfirmationNouveauMotDePasseErreur);
        Assert.Equal(0, service.Appels);
    }

    [Theory]
    [InlineData("AncienSecret-77", "Le nouveau mot de passe doit être différent de l'actuel.")]
    [InlineData("Cartable-mtraore-26", "Le nouveau mot de passe ne doit pas contenir votre identifiant.")]
    [InlineData("123456789012", "Ce mot de passe est trop simple (caractères répétés, suite évidente ou mot de passe courant). Choisissez-en un autre.")]
    public async Task Les_regles_du_nouveau_mot_de_passe_sont_celles_du_domaine(string nouveau, string message)
    {
        var (vm, service, _) = CreerMotDePasse();
        Saisir(vm, nouveau: nouveau);

        await vm.ChangerCommand.ExecuteAsync(null);

        Assert.Equal(message, vm.NouveauMotDePasseErreur);
        Assert.Equal(0, service.Appels);
    }

    [Fact]
    public async Task Une_confirmation_differente_est_refusee_avec_son_message()
    {
        var (vm, service, modale) = CreerMotDePasse();
        Saisir(vm, confirmation: Nouveau + "x");

        await vm.ChangerCommand.ExecuteAsync(null);

        Assert.Null(vm.NouveauMotDePasseErreur);
        Assert.Equal("Les deux mots de passe ne correspondent pas.", vm.ConfirmationNouveauMotDePasseErreur);
        Assert.Empty(modale.Confirmations);
        Assert.Equal(0, service.Appels);
    }

    [Fact]
    public async Task Une_confirmation_vide_est_exigee()
    {
        var (vm, _, _) = CreerMotDePasse();
        Saisir(vm);
        vm.ConfirmationNouveauMotDePasse = string.Empty;

        await vm.ChangerCommand.ExecuteAsync(null);

        Assert.Equal("Confirmez le nouveau mot de passe.", vm.ConfirmationNouveauMotDePasseErreur);
    }

    [Fact]
    public async Task La_modale_de_confirmation_dit_la_consequence_hors_ligne_avant_de_changer()
    {
        var (vm, service, modale) = CreerMotDePasse();
        Saisir(vm);

        await vm.ChangerCommand.ExecuteAsync(null);

        var confirmation = Assert.Single(modale.Confirmations);
        Assert.Equal("Changer votre mot de passe ?", confirmation.Titre);
        Assert.Equal("Changer le mot de passe", confirmation.TexteConfirmer);
        Assert.False(confirmation.Destructif);
        Assert.Contains("ancien mot de passe cessera de fonctionner", confirmation.Message);
        Assert.Contains("prochaine synchronisation", confirmation.Message);
        Assert.Contains("seul un administrateur pourra le réinitialiser", confirmation.Message);
        Assert.Equal(1, service.Appels);
    }

    [Fact]
    public async Task Annuler_la_modale_ne_change_rien_ne_dit_rien_et_conserve_la_saisie()
    {
        var (vm, service, modale) = CreerMotDePasse(confirme: false);
        Saisir(vm);

        await vm.ChangerCommand.ExecuteAsync(null);

        Assert.Single(modale.Confirmations);
        Assert.Equal(0, service.Appels);
        Assert.Null(vm.MessageSucces);
        Assert.Null(vm.MessageErreur);
        Assert.Equal(Nouveau, vm.NouveauMotDePasse);
        Assert.False(vm.EstEnCours);
    }

    [Fact]
    public async Task Un_changement_reussi_transmet_les_deux_mots_de_passe_vide_les_champs_et_annonce_le_succes()
    {
        var (vm, service, _) = CreerMotDePasse();
        Saisir(vm);

        await vm.ChangerCommand.ExecuteAsync(null);

        Assert.Equal(new ChangerMotDePasseApiRequest(Ancien, Nouveau), service.DerniereDemande);
        Assert.Equal(ChangementMotDePasseViewModel.MessageReussite, vm.MessageSucces);
        Assert.Contains("prochaine synchronisation", vm.MessageSucces);
        Assert.Null(vm.MessageErreur);
        Assert.Equal(string.Empty, vm.MotDePasseActuel);
        Assert.Equal(string.Empty, vm.NouveauMotDePasse);
        Assert.Equal(string.Empty, vm.ConfirmationNouveauMotDePasse);
        Assert.False(vm.EstEnCours);
    }

    [Fact]
    public async Task Le_resultat_precedent_disparait_des_que_l_utilisateur_recommence_a_saisir()
    {
        var (vm, _, _) = CreerMotDePasse();
        Saisir(vm);
        await vm.ChangerCommand.ExecuteAsync(null);
        Assert.NotNull(vm.MessageSucces);

        vm.MotDePasseActuel = "a";

        Assert.Null(vm.MessageSucces);
    }

    [Fact]
    public async Task Un_message_de_regle_metier_du_service_est_affiche_tel_quel_et_la_saisie_est_conservee()
    {
        var (vm, service, _) = CreerMotDePasse();
        service.Echec = new DomainException("Le mot de passe actuel est incorrect. Il vous reste 3 essais avant un blocage de 15 minutes.");
        Saisir(vm);

        await vm.ChangerCommand.ExecuteAsync(null);

        Assert.Equal("Le mot de passe actuel est incorrect. Il vous reste 3 essais avant un blocage de 15 minutes.", vm.MessageErreur);
        Assert.Null(vm.MessageSucces);
        Assert.Equal(Nouveau, vm.NouveauMotDePasse);
        Assert.False(vm.EstEnCours);
    }

    [Fact]
    public async Task Une_erreur_technique_donne_le_message_du_mot_de_passe_jamais_le_texte_de_l_exception()
    {
        var (vm, service, _) = CreerMotDePasse();
        service.Echec = new InvalidOperationException("SQLite Error 5: 'database is locked'");
        Saisir(vm);

        await vm.ChangerCommand.ExecuteAsync(null);

        Assert.Equal("Le mot de passe n'a pas pu être modifié. Votre ancien mot de passe reste valable. Réessayez.", vm.MessageErreur);
        Assert.DoesNotContain("SQLite", vm.MessageErreur);
    }

    [Fact]
    public async Task Une_modale_deja_ouverte_donne_un_message_et_ne_change_rien()
    {
        var service = new FauxUtilisateurs();
        var vm = new ChangementMotDePasseViewModel(service, new ModaleDejaOuverte()) { Identifiant = "mtraore" };
        Saisir(vm);

        await vm.ChangerCommand.ExecuteAsync(null);

        Assert.Equal(0, service.Appels);
        Assert.Equal("Le mot de passe n'a pas pu être modifié. Votre ancien mot de passe reste valable. Réessayez.", vm.MessageErreur);
    }

    [Fact]
    public async Task Pendant_le_changement_un_second_clic_est_ignore()
    {
        var (vm, service, _) = CreerMotDePasse();
        service.Retenir = new TaskCompletionSource();
        Saisir(vm);

        var premier = vm.ChangerCommand.ExecuteAsync(null);
        await AttendreAsync(() => vm.EstEnCours);
        await vm.ChangerCommand.ExecuteAsync(null);
        service.Retenir.SetResult();
        await premier;

        Assert.Equal(1, service.Appels);
        Assert.False(vm.EstEnCours);
    }

    [Fact]
    public void Les_criteres_suivent_la_saisie_du_nouveau_mot_de_passe_et_de_l_identifiant()
    {
        var (vm, _, _) = CreerMotDePasse(identifiant: null);
        Assert.All(vm.Criteres, c => Assert.False(c.Satisfait));

        vm.NouveauMotDePasse = Nouveau;
        Assert.All(vm.Criteres, c => Assert.True(c.Satisfait));

        vm.Identifiant = "cartable";
        Assert.False(vm.Criteres[2].Satisfait);

        vm.MotDePasseActuel = Nouveau;
        Assert.False(vm.Criteres[1].Satisfait);
    }

    [Fact]
    public void Reinitialiser_vide_les_champs_les_erreurs_et_le_resultat()
    {
        var (vm, _, _) = CreerMotDePasse();
        Saisir(vm);
        vm.NouveauMotDePasseErreur = "x";
        vm.MotDePasseActuelErreur = "y";
        vm.ConfirmationNouveauMotDePasseErreur = "z";

        vm.Reinitialiser();

        Assert.Equal(string.Empty, vm.MotDePasseActuel);
        Assert.Equal(string.Empty, vm.NouveauMotDePasse);
        Assert.Equal(string.Empty, vm.ConfirmationNouveauMotDePasse);
        Assert.Null(vm.MotDePasseActuelErreur);
        Assert.Null(vm.NouveauMotDePasseErreur);
        Assert.Null(vm.ConfirmationNouveauMotDePasseErreur);
        Assert.All(vm.Criteres, c => Assert.False(c.Satisfait));
    }

    [Fact]
    public async Task Une_saisie_corrige_efface_l_erreur_de_son_champ()
    {
        var (vm, _, _) = CreerMotDePasse();
        await vm.ChangerCommand.ExecuteAsync(null);
        Assert.NotNull(vm.NouveauMotDePasseErreur);

        vm.NouveauMotDePasse = "a";

        Assert.Null(vm.NouveauMotDePasseErreur);
    }

    // ====================================================================================================
    // Mon compte
    // ====================================================================================================

    [Fact]
    public async Task Mon_compte_affiche_le_nom_l_identifiant_le_role_l_etablissement_et_la_derniere_connexion()
    {
        var service = new FauxMonCompte
        {
            Profil = new ProfilCompte(Guid.NewGuid(), "Moussa Traoré", "mtraore", "Comptable", "École de Test", DateTime.UtcNow.AddHours(-3)),
        };
        var vm = new MonCompteViewModel(service, new FauxModaleScriptee());

        await vm.ChargerAsync();

        Assert.Equal("Moussa Traoré", vm.NomComplet);
        Assert.Equal("MT", vm.Initiales);
        Assert.Equal("mtraore", vm.NomUtilisateur);
        Assert.Equal("mtraore", vm.IdentifiantTexte);
        Assert.Equal("Comptable", vm.RoleTexte);
        Assert.Equal("École de Test", vm.EtablissementTexte);
        Assert.StartsWith("il y a 3 h", vm.DerniereConnexionTexte);
        Assert.False(vm.ProfilIntrouvable);
        Assert.False(vm.ChargementEchoue);
    }

    [Fact]
    public async Task Un_compte_pas_encore_arrive_sur_ce_poste_montre_ce_que_la_session_sait_sans_inventer_le_reste()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Awa Diop", [], false, "Secrétariat");
        var vm = new MonCompteViewModel(new FauxMonCompte { Profil = null }, new FauxModaleScriptee());

        await vm.ChargerAsync();

        Assert.True(vm.ProfilIntrouvable);
        Assert.Equal("Awa Diop", vm.NomComplet);
        Assert.Equal("Secrétariat", vm.RoleTexte);
        Assert.Equal("—", vm.IdentifiantTexte);
        Assert.Equal("—", vm.EtablissementTexte);
        Assert.Equal("—", vm.DerniereConnexionTexte);
        Assert.False(vm.ChargementEchoue);
    }

    [Fact]
    public async Task Un_echec_de_lecture_du_compte_donne_un_message_dedie_et_verrouille_le_bloc()
    {
        var vm = new MonCompteViewModel(new FauxMonCompte { Echec = new InvalidOperationException("SQLite Error 14") }, new FauxModaleScriptee());

        await vm.ChargerAsync();

        Assert.True(vm.ChargementEchoue);
        Assert.Equal("Votre compte n'a pas pu être lu sur ce poste. Réessayez.", vm.ErreurChargement);
        Assert.DoesNotContain("SQLite", vm.ErreurChargement);
    }

    [Fact]
    public async Task Se_deconnecter_demande_confirmation_et_n_agit_pas_si_l_utilisateur_refuse()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Moussa Traoré", []);
        var modale = new FauxModaleScriptee { ReponseConfirmation = false };
        var vm = new MonCompteViewModel(new FauxMonCompte(), modale);
        var evenements = 0;
        vm.DeconnexionConfirmee += (_, _) => evenements++;

        await vm.SeDeconnecterCommand.ExecuteAsync(null);

        var confirmation = Assert.Single(modale.Confirmations);
        Assert.Equal("Se déconnecter", confirmation.Titre);
        Assert.True(confirmation.Destructif);
        Assert.Equal(0, evenements);
        Assert.True(SessionUtilisateur.EstConnecte);
    }

    [Fact]
    public async Task Se_deconnecter_confirme_ferme_la_session_et_leve_l_evenement()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Moussa Traoré", []);
        var modale = new FauxModaleScriptee { ReponseConfirmation = true };
        var vm = new MonCompteViewModel(new FauxMonCompte(), modale);
        var evenements = 0;
        vm.DeconnexionConfirmee += (_, _) => evenements++;

        await vm.SeDeconnecterCommand.ExecuteAsync(null);

        Assert.Equal(1, evenements);
        Assert.False(SessionUtilisateur.EstConnecte);
    }

    // ====================================================================================================
    // Postes
    // ====================================================================================================

    private static AppareilApiDto Poste(string nom, DateTime? sync = null, StatutLicenceAppareil? statut = null, bool cePoste = false) =>
        new(Guid.NewGuid(), nom, "Desktop", sync, statut, null, false, cePoste);

    [Fact]
    public async Task Les_postes_sont_charges_avec_ce_poste_le_statut_et_la_fraicheur()
    {
        var service = new FauxAppareils
        {
            Postes = [Poste("Poste direction", DateTime.UtcNow.AddHours(-2), StatutLicenceAppareil.Autorise, cePoste: true), Poste("Poste secrétariat")],
        };
        var vm = new PostesViewModel(service);

        await vm.ChargerAsync();

        Assert.Equal(2, vm.Lignes.Count);
        Assert.True(vm.Lignes[0].EstCePoste);
        Assert.Equal("Autorisé", vm.Lignes[0].StatutTexte);
        Assert.StartsWith("Synchronisé il y a 2 h", vm.Lignes[0].SynchroTexte);
        Assert.Equal("Jamais synchronisé", vm.Lignes[1].SynchroTexte);
        Assert.False(vm.EstVide);
        Assert.False(vm.ChargementEchoue);
    }

    [Fact]
    public async Task Aucun_poste_connu_donne_l_etat_vide_et_non_une_erreur()
    {
        var vm = new PostesViewModel(new FauxAppareils());

        await vm.ChargerAsync();

        Assert.True(vm.EstVide);
        Assert.Empty(vm.Lignes);
        Assert.False(vm.ChargementEchoue);
    }

    [Fact]
    public async Task Un_echec_de_lecture_des_postes_donne_un_message_dedie_sans_etat_vide_trompeur()
    {
        var vm = new PostesViewModel(new FauxAppareils { Echec = new InvalidOperationException("SQLite Error 14") });

        await vm.ChargerAsync();

        Assert.True(vm.ChargementEchoue);
        Assert.Equal("Les postes n'ont pas pu être chargés. Vos données restent sur ce poste ; réessayez.", vm.ErreurChargement);
        Assert.False(vm.EstVide);
    }

    [Fact]
    public async Task Actualiser_relit_la_liste_sans_doublon()
    {
        var service = new FauxAppareils { Postes = [Poste("Poste direction")] };
        var vm = new PostesViewModel(service);
        await vm.ChargerAsync();

        service.Postes = [Poste("Poste direction"), Poste("Poste comptabilité")];
        await vm.ActualiserCommand.ExecuteAsync(null);

        Assert.Equal(2, vm.Lignes.Count);
        Assert.Equal(2, service.Appels);
    }

    [Fact]
    public async Task Deux_chargements_simultanes_ne_dupliquent_pas_les_lignes()
    {
        var service = new FauxAppareils { Postes = [Poste("Poste direction"), Poste("Poste comptabilité")], Delai = TimeSpan.FromMilliseconds(40) };
        var vm = new PostesViewModel(service);

        await Task.WhenAll(vm.ChargerAsync(), vm.ChargerAsync(), vm.ChargerAsync());

        Assert.Equal(2, vm.Lignes.Count);
    }

    [Fact]
    public async Task L_aide_depend_du_droit_de_consulter_tous_les_postes()
    {
        var vm = new PostesViewModel(new FauxAppareils());

        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);
        await vm.ChargerAsync();
        Assert.Contains("uniquement ce poste", vm.AideTexte);

        // JournalAuditConsulter, pas AppareilConsulter (2026-10-18) : AppareilConsulter est
        // devenu une permission "socle" accordée à tous les rôles pour la synchro (voir
        // PostesViewModel.cs), donc plus pertinente ici pour distinguer un admin.
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", [CodesPermission.JournalAuditConsulter]);
        await vm.ChargerAsync();
        Assert.Contains("support GénieSchool", vm.AideTexte);
    }

    // ====================================================================================================
    // Aperçu du journal
    // ====================================================================================================

    private static JournalAuditEntreeApiDto Entree(string action = "creation") =>
        new(Guid.NewGuid(), DateTime.UtcNow, "Aminata Souleymane", action, "frais", "TypeFrais", Guid.NewGuid(), null, "Nom=Cantine");

    [Fact]
    public async Task L_apercu_lit_cinq_entrees_lisibles_pour_qui_a_le_droit()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", [CodesPermission.JournalAuditConsulter]);
        var service = new FauxJournal { Entrees = Enumerable.Range(0, 8).Select(_ => Entree()).ToList() };
        var vm = new ApercuJournalViewModel(service);

        await vm.ChargerAsync();

        Assert.True(vm.PeutConsulter);
        Assert.Equal(5, service.DerniereTaille);
        Assert.Equal(5, vm.Entrees.Count);
        Assert.Equal("Création", vm.Entrees[0].Action);
        Assert.Equal("Nom : Cantine", vm.Entrees[0].Detail);
        Assert.False(vm.EstVide);
    }

    [Fact]
    public async Task Sans_le_droit_l_apercu_ne_lit_rien_et_ne_signale_aucune_erreur()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", []);
        var service = new FauxJournal { Entrees = [Entree()] };
        var vm = new ApercuJournalViewModel(service);

        await vm.ChargerAsync();

        Assert.False(vm.PeutConsulter);
        Assert.Equal(0, service.AppelsPage);
        Assert.Empty(vm.Entrees);
        Assert.False(vm.ChargementEchoue);
        Assert.False(vm.EstVide);
    }

    [Fact]
    public async Task Un_journal_vide_se_dit_dans_l_apercu()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", [CodesPermission.JournalAuditConsulter]);
        var vm = new ApercuJournalViewModel(new FauxJournal());

        await vm.ChargerAsync();

        Assert.True(vm.EstVide);
        Assert.Empty(vm.Entrees);
    }

    [Fact]
    public async Task Un_echec_de_lecture_du_journal_donne_un_message_dedie()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", [CodesPermission.JournalAuditConsulter]);
        var vm = new ApercuJournalViewModel(new FauxJournal { Echec = new InvalidOperationException("SQLite Error 14") });

        await vm.ChargerAsync();

        Assert.True(vm.ChargementEchoue);
        Assert.Equal("Le journal n'a pas pu être chargé. Réessayez.", vm.ErreurChargement);
        Assert.False(vm.EstVide);
    }

    [Fact]
    public void Voir_tout_demande_le_journal_complet()
    {
        var vm = new ApercuJournalViewModel(new FauxJournal());
        var demandes = 0;
        vm.VoirToutDemande += (_, _) => demandes++;

        vm.VoirToutCommand.Execute(null);

        Assert.Equal(1, demandes);
    }

    // ====================================================================================================
    // Assemblage de l'onglet
    // ====================================================================================================

    private static (ParametresSecuriteViewModel Vm, FauxUtilisateurs Utilisateurs) CreerOnglet(
        FauxMonCompte? compte = null, FauxJournal? journal = null, FauxAppareils? appareils = null, FauxModaleScriptee? modale = null)
    {
        var utilisateurs = new FauxUtilisateurs();
        var vm = new ParametresSecuriteViewModel(utilisateurs, appareils ?? new FauxAppareils(), compte ?? new FauxMonCompte(), journal ?? new FauxJournal(), modale ?? new FauxModaleScriptee());
        return (vm, utilisateurs);
    }

    [Fact]
    public async Task Actualiser_relit_les_quatre_blocs_et_vide_le_formulaire_de_mot_de_passe()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Moussa Traoré", [CodesPermission.JournalAuditConsulter, CodesPermission.AppareilConsulter]);
        var compte = new FauxMonCompte { Profil = new ProfilCompte(Guid.NewGuid(), "Moussa Traoré", "mtraore", "Comptable", "École de Test", null) };
        var appareils = new FauxAppareils { Postes = [Poste("Poste direction", cePoste: true)] };
        var journal = new FauxJournal { Entrees = [Entree()] };
        var (vm, _) = CreerOnglet(compte, journal, appareils);
        vm.MotDePasse.MotDePasseActuel = "reste-de-la-visite-precedente";

        await vm.ActualiserAsync();

        Assert.Equal("Moussa Traoré", vm.Compte.NomComplet);
        Assert.Single(vm.Postes.Lignes);
        Assert.Single(vm.Journal.Entrees);
        Assert.Equal(string.Empty, vm.MotDePasse.MotDePasseActuel);
    }

    [Fact]
    public async Task L_echec_d_un_bloc_n_empeche_pas_les_autres_de_se_charger()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Moussa Traoré", [CodesPermission.JournalAuditConsulter]);
        var compte = new FauxMonCompte { Echec = new InvalidOperationException("panne") };
        var appareils = new FauxAppareils { Postes = [Poste("Poste direction", cePoste: true)] };
        var (vm, _) = CreerOnglet(compte, new FauxJournal { Entrees = [Entree()] }, appareils);

        await vm.ActualiserAsync();

        Assert.True(vm.Compte.ChargementEchoue);
        Assert.Single(vm.Postes.Lignes);
        Assert.Single(vm.Journal.Entrees);
    }

    [Fact]
    public async Task Sans_permission_securite_ActualiserAsync_pose_un_message_de_refus_sans_recharger_les_blocs()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["eleve.consulter"]);
        try
        {
            var appareils = new FauxAppareils { Postes = [Poste("Poste direction", cePoste: true)] };
            var journal = new FauxJournal { Entrees = [Entree()] };
            var (vm, _) = CreerOnglet(appareils: appareils, journal: journal);

            await vm.ActualiserAsync();

            Assert.Equal("Vous n'avez pas le droit de consulter cet écran. Demandez à un administrateur de le faire.", vm.AccesRefuseMessage);
            Assert.Empty(vm.Postes.Lignes);
            Assert.Empty(vm.Journal.Entrees);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task L_identifiant_du_profil_alimente_les_regles_du_mot_de_passe()
    {
        var compte = new FauxMonCompte { Profil = new ProfilCompte(Guid.NewGuid(), "Moussa Traoré", "mtraore", null, null, null) };
        var (vm, _) = CreerOnglet(compte);

        await vm.Compte.ChargerAsync();

        Assert.Equal("mtraore", vm.MotDePasse.Identifiant);
        vm.MotDePasse.NouveauMotDePasse = "Cartable-mtraore-26";
        Assert.False(vm.MotDePasse.Criteres[2].Satisfait);
    }

    [Fact]
    public void Le_mode_compact_est_propage_aux_quatre_blocs()
    {
        var (vm, _) = CreerOnglet();

        vm.EstCompact = true;

        Assert.True(vm.Compte.EstCompact);
        Assert.True(vm.MotDePasse.EstCompact);
        Assert.True(vm.Postes.EstCompact);
        Assert.True(vm.Journal.EstCompact);
    }

    [Fact]
    public void Les_demandes_de_navigation_des_blocs_remontent_avec_leur_cle()
    {
        var (vm, _) = CreerOnglet();
        var cles = new List<string>();
        vm.NavigationDemandee += (_, cle) => cles.Add(cle);

        vm.Journal.VoirToutCommand.Execute(null);

        Assert.Equal(["journal-audit"], cles);
    }

    [Fact]
    public async Task Une_deconnexion_confirmee_demande_l_ecran_de_connexion()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Moussa Traoré", []);
        var (vm, _) = CreerOnglet(modale: new FauxModaleScriptee { ReponseConfirmation = true });
        var cles = new List<string>();
        vm.NavigationDemandee += (_, cle) => cles.Add(cle);

        await vm.Compte.SeDeconnecterCommand.ExecuteAsync(null);

        Assert.Equal(["deconnexion"], cles);
    }
}
