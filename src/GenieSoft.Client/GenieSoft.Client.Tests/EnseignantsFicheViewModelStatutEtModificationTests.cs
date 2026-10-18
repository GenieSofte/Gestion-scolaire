using System;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Exceptions;
using Xunit;
using static GenieSoft.Client.Tests.FicheEnseignantFabrique;

namespace GenieSoft.Client.Tests;

/// <summary>Archiver / Réactiver et Modifier depuis la Fiche Enseignant (RAPPORT.md §108) : droit, constats annoncés, messages de succès et d'échec par option, et la régression du défaut C1 du §107
/// (la fiche restait figée sur l'ancienne identité après « Modifier », et une seconde modification pouvait écraser la première).</summary>
[Collection("État applicatif statique séquentiel")]
public class EnseignantsFicheViewModelStatutEtModificationTests
{
    private static readonly string[] DroitsStatut = [CodesPermission.EnseignantDesactiver];
    private static readonly string[] DroitsModifier = [CodesPermission.EnseignantModifier];

    private static void FermerModalesRestantes()
    {
        if (ServiceModal.Instance.ModalActif is ArchiverEnseignantViewModel archiver) archiver.AnnulerCommand.Execute(null);
        if (ServiceModal.Instance.ModalActif is ModifierEnseignantViewModel modifier) modifier.AnnulerCommand.Execute(null);
        if (ServiceModal.Instance.ModalActif is ConfirmationViewModel confirmation) confirmation.AnnulerCommand.Execute(null);
    }

    // ----- Archiver -----

    [Fact]
    public async Task Archiver_annonce_les_consequences_reelles_puis_archive_et_relit_le_dossier()
    {
        try
        {
            var (vm, service, enseignants, _, identite) = await CreerAsync(
                s => s.Signaux = new SignauxEnseignant(2, 6, 1, [new AbsenceClasse(Guid.NewGuid(), "3ème A", 3)]), permissions: DroitsStatut);
            enseignants.ApresChangementStatut = (_, actif) => service.Identite = identite with { Actif = actif };

            var tache = vm.BasculerActifCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ArchiverEnseignantViewModel>(ServiceModal.Instance.ModalActif);

            Assert.Equal("Archiver Zeinabou Moussa", modale.Titre);
            Assert.Equal(
            [
                "Titulaire de 2 classes (2026-2027) : pensez à désigner un autre titulaire.",
                "6 créneaux dans l'emploi du temps (2026-2027) : ils restent à réaffecter.",
                "1 évaluation en brouillon (2026-2027) : elles ne seront pas supprimées.",
                "3 absences ou retards en attente de justification dans ses classes.",
            ], modale.Constats);
            Assert.Contains("réactivé à tout moment", modale.Consigne);

            await modale.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal((identite.Id, false), Assert.Single(enseignants.ChangementsStatut));
            Assert.Equal("Le dossier de Zeinabou Moussa a été archivé. Il reste consultable et peut être réactivé à tout moment.", vm.MessageConfirmation);
            Assert.Null(vm.MessageEchec);
            Assert.False(vm.ActifAffiche);
            Assert.Equal("Archivé", vm.StatutAffiche);
            // Les constats ont été demandés pour l'année en cours seulement.
            Assert.Equal([AnneeEnCours.Id], service.DernieresAnneesSignaux!.ToArray());
        }
        finally { FermerModalesRestantes(); Nettoyer(); }
    }

    [Fact]
    public async Task Sans_rien_a_signaler_la_modale_n_affiche_aucun_constat()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync(permissions: DroitsStatut);

            var tache = vm.BasculerActifCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ArchiverEnseignantViewModel>(ServiceModal.Instance.ModalActif);

            Assert.False(modale.ADesConstats);
            modale.AnnulerCommand.Execute(null);
            await tache;
        }
        finally { FermerModalesRestantes(); Nettoyer(); }
    }

    [Fact]
    public async Task Annuler_la_modale_ne_change_rien_et_n_annonce_rien()
    {
        try
        {
            var (vm, _, enseignants, _, _) = await CreerAsync(permissions: DroitsStatut);

            var tache = vm.BasculerActifCommand.ExecuteAsync(null);
            Assert.IsType<ArchiverEnseignantViewModel>(ServiceModal.Instance.ModalActif).AnnulerCommand.Execute(null);
            await tache;

            Assert.Empty(enseignants.ChangementsStatut);
            Assert.Null(vm.MessageConfirmation);
            Assert.Null(vm.MessageEchec);
            Assert.True(vm.ActifAffiche);
        }
        finally { FermerModalesRestantes(); Nettoyer(); }
    }

    [Fact]
    public async Task Les_constats_illisibles_n_empechent_pas_l_archivage()
    {
        try
        {
            var (vm, _, enseignants, _, _) = await CreerAsync(s => s.Pannes.Add("Signaux"), permissions: DroitsStatut);
            // La panne simulée des signaux touche aussi les alertes de la fiche : seule la modale nous intéresse ici.

            var tache = vm.BasculerActifCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ArchiverEnseignantViewModel>(ServiceModal.Instance.ModalActif);
            Assert.False(modale.ADesConstats);
            await modale.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Single(enseignants.ChangementsStatut);
        }
        finally { FermerModalesRestantes(); Nettoyer(); }
    }

    [Fact]
    public async Task Un_echec_pendant_l_archivage_reste_dans_la_modale_avec_un_message_sans_detail_technique()
    {
        try
        {
            var (vm, _, enseignants, _, _) = await CreerAsync(permissions: DroitsStatut);
            enseignants.EchecChangementStatut = new InvalidOperationException("SQLite Error 5: 'database is locked'");

            var tache = vm.BasculerActifCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ArchiverEnseignantViewModel>(ServiceModal.Instance.ModalActif);
            await modale.ConfirmerCommand.ExecuteAsync(null);

            Assert.Same(modale, ServiceModal.Instance.ModalActif);
            Assert.Equal("L'archivage de Zeinabou Moussa n'a pas abouti. Aucune modification n'a été enregistrée. Réessayez.", modale.MessageErreur);
            Assert.DoesNotContain("SQLite", modale.MessageErreur);
            Assert.False(modale.EstEnCours);

            // Le message écrit pour l'utilisateur (domaine) est repris tel quel.
            enseignants.EchecChangementStatut = new DomainException("Enseignant introuvable.");
            await modale.ConfirmerCommand.ExecuteAsync(null);
            Assert.Equal("Impossible d'archiver Zeinabou Moussa : Enseignant introuvable.", modale.MessageErreur);

            modale.AnnulerCommand.Execute(null);
            await tache;
            Assert.True(vm.ActifAffiche);
        }
        finally { FermerModalesRestantes(); Nettoyer(); }
    }

    [Fact]
    public async Task Sans_le_droit_l_archivage_est_refuse_avec_un_message_et_sans_modale()
    {
        try
        {
            var (vm, _, enseignants, _, _) = await CreerAsync();

            await vm.BasculerActifCommand.ExecuteAsync(null);

            Assert.Null(ServiceModal.Instance.ModalActif);
            Assert.Equal("Vous n'avez pas le droit d'archiver un enseignant. Demandez à un administrateur de le faire.", vm.MessageEchec);
            Assert.Empty(enseignants.ChangementsStatut);
        }
        finally { FermerModalesRestantes(); Nettoyer(); }
    }

    // ----- Réactiver -----

    [Fact]
    public async Task Reactiver_se_fait_sans_modale_avec_un_message_de_succes_et_relit_le_dossier()
    {
        try
        {
            var (vm, service, enseignants, _, identite) = await CreerAsync(actif: false, permissions: DroitsStatut);
            enseignants.ApresChangementStatut = (_, actif) => service.Identite = identite with { Actif = actif };
            Assert.Equal("Archivé", vm.StatutAffiche);

            await vm.BasculerActifCommand.ExecuteAsync(null);

            Assert.Null(ServiceModal.Instance.ModalActif);
            Assert.Equal((identite.Id, true), Assert.Single(enseignants.ChangementsStatut));
            Assert.Equal("Le dossier de Zeinabou Moussa est de nouveau actif.", vm.MessageConfirmation);
            Assert.True(vm.ActifAffiche);
            Assert.Equal("Actif", vm.StatutAffiche);
        }
        finally { FermerModalesRestantes(); Nettoyer(); }
    }

    [Fact]
    public async Task Un_echec_de_reactivation_a_son_propre_message_et_ne_change_pas_le_statut_affiche()
    {
        try
        {
            var (vm, _, enseignants, _, _) = await CreerAsync(actif: false, permissions: DroitsStatut);
            enseignants.EchecChangementStatut = new InvalidOperationException("boom NullReferenceException");

            await vm.BasculerActifCommand.ExecuteAsync(null);

            Assert.Equal("La réactivation de Zeinabou Moussa n'a pas abouti. Aucune modification n'a été enregistrée. Réessayez.", vm.MessageEchec);
            Assert.DoesNotContain("NullReference", vm.MessageEchec);
            Assert.Null(vm.MessageConfirmation);
            Assert.False(vm.ActifAffiche);

            enseignants.EchecChangementStatut = new DomainException("Enseignant introuvable.");
            await vm.BasculerActifCommand.ExecuteAsync(null);
            Assert.Equal("Zeinabou Moussa n'a pas pu être réactivé : Enseignant introuvable.", vm.MessageEchec);
        }
        finally { FermerModalesRestantes(); Nettoyer(); }
    }

    [Fact]
    public async Task Sans_le_droit_la_reactivation_est_refusee()
    {
        try
        {
            var (vm, _, enseignants, _, _) = await CreerAsync(actif: false);

            await vm.BasculerActifCommand.ExecuteAsync(null);

            Assert.Equal("Vous n'avez pas le droit de réactiver un enseignant. Demandez à un administrateur de le faire.", vm.MessageEchec);
            Assert.Empty(enseignants.ChangementsStatut);
        }
        finally { FermerModalesRestantes(); Nettoyer(); }
    }

    // ----- Modifier -----

    [Fact]
    public async Task Modifier_envoie_les_champs_saisis_puis_relit_le_dossier_et_annonce_le_succes()
    {
        try
        {
            var (vm, service, enseignants, _, identite) = await CreerAsync(permissions: DroitsModifier);
            enseignants.ApresModification = (_, r) =>
                service.Identite = identite with { Prenom = r.Prenom, Nom = r.Nom, Telephone = r.Telephone, Email = r.Email, Qualification = r.Qualification, Specialite = r.Specialite };

            var tache = vm.ModifierCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ModifierEnseignantViewModel>(ServiceModal.Instance.ModalActif);
            modale.Prenom = "Fatouma";
            modale.Telephone = "+227 96 00 00 00";
            modale.Email = "fatouma@ecole.ne";
            await modale.EnregistrerCommand.ExecuteAsync(null);
            await tache;

            var (id, requete) = Assert.Single(enseignants.Modifications);
            Assert.Equal(identite.Id, id);
            Assert.Equal("Fatouma", requete.Prenom);
            Assert.Equal("+227 96 00 00 00", requete.Telephone);
            Assert.Equal("Le dossier de Fatouma Moussa a été mis à jour.", vm.MessageConfirmation);
            Assert.Equal("Fatouma Moussa", vm.NomAffiche);
            Assert.Equal("FM", vm.InitialesAffichees);
            Assert.Equal("fatouma@ecole.ne", vm.EmailAffiche);
            Assert.Equal(["Enseignants", "Fatouma Moussa"], vm.FilAriane.Select(m => m.Texte));
        }
        finally { FermerModalesRestantes(); Nettoyer(); }
    }

    /// <summary>Régression du défaut C1 : le champ <c>_enseignant</c> n'était jamais rafraîchi. Après une première modification, rouvrir « Modifier » préremplissait les anciennes valeurs, et
    /// l'enregistrer réécrivait par-dessus la première modification.</summary>
    [Fact]
    public async Task Une_seconde_modification_part_des_valeurs_deja_modifiees_et_n_ecrase_pas_la_premiere()
    {
        try
        {
            var (vm, service, enseignants, _, identite) = await CreerAsync(permissions: DroitsModifier);
            enseignants.ApresModification = (_, r) =>
                service.Identite = identite with { Prenom = r.Prenom, Nom = r.Nom, Telephone = r.Telephone, Email = r.Email, Qualification = r.Qualification, Specialite = r.Specialite };

            // Première modification : le téléphone.
            var premiere = vm.ModifierCommand.ExecuteAsync(null);
            var modale1 = Assert.IsType<ModifierEnseignantViewModel>(ServiceModal.Instance.ModalActif);
            modale1.Telephone = "+227 96 00 00 00";
            await modale1.EnregistrerCommand.ExecuteAsync(null);
            await premiere;

            // Seconde modification : la modale doit être préremplie avec le NOUVEAU téléphone.
            var seconde = vm.ModifierCommand.ExecuteAsync(null);
            var modale2 = Assert.IsType<ModifierEnseignantViewModel>(ServiceModal.Instance.ModalActif);
            Assert.Equal("+227 96 00 00 00", modale2.Telephone);
            modale2.Specialite = "Physique";
            await modale2.EnregistrerCommand.ExecuteAsync(null);
            await seconde;

            var derniere = enseignants.Modifications.Last().Requete;
            Assert.Equal("+227 96 00 00 00", derniere.Telephone);
            Assert.Equal("Physique", derniere.Specialite);
            Assert.Equal("Physique", vm.SpecialiteAffichee);
        }
        finally { FermerModalesRestantes(); Nettoyer(); }
    }

    [Fact]
    public async Task Annuler_la_modification_ne_change_rien_et_n_annonce_rien()
    {
        try
        {
            var (vm, _, enseignants, _, _) = await CreerAsync(permissions: DroitsModifier);

            var tache = vm.ModifierCommand.ExecuteAsync(null);
            Assert.IsType<ModifierEnseignantViewModel>(ServiceModal.Instance.ModalActif).AnnulerCommand.Execute(null);
            await tache;

            Assert.Empty(enseignants.Modifications);
            Assert.Null(vm.MessageConfirmation);
        }
        finally { FermerModalesRestantes(); Nettoyer(); }
    }

    [Fact]
    public async Task Sans_le_droit_Modifier_est_refuse_sans_ouvrir_la_modale()
    {
        try
        {
            var (vm, _, _, _, _) = await CreerAsync();

            await vm.ModifierCommand.ExecuteAsync(null);

            Assert.Null(ServiceModal.Instance.ModalActif);
            Assert.Equal("Vous n'avez pas le droit de modifier un enseignant. Demandez à un administrateur de le faire.", vm.MessageEchec);
        }
        finally { FermerModalesRestantes(); Nettoyer(); }
    }

    [Fact]
    public async Task Si_la_liste_des_statuts_est_illisible_Modifier_le_dit_au_lieu_de_planter()
    {
        try
        {
            SessionUtilisateur.Fermer();
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", DroitsModifier);
            var identite = Identite();
            ContexteFicheEnseignant.Prochain = Ligne(identite);
            var vm = new EnseignantsFicheViewModel(
                new FauxServiceFicheEnseignant { Identite = identite, Annees = [AnneeEnCours] }, new FauxEnseignantRepositoryFiche(),
                new FauxStatutEnseignantRepositoryFiche { EnPanne = true }, new FausseMatiereRepositoryFiche(), new FauxDocumentEnseignantRepositoryFiche(), () => Maintenant);
            await vm.ChargementInitial;

            await vm.ModifierCommand.ExecuteAsync(null);

            Assert.Null(ServiceModal.Instance.ModalActif);
            Assert.Equal("Le formulaire de modification de Zeinabou Moussa n'a pas pu s'ouvrir : la liste des statuts n'a pas pu être lue. Réessayez.", vm.MessageEchec);
            Assert.DoesNotContain("Panne simulée", vm.MessageEchec);
        }
        finally { FermerModalesRestantes(); Nettoyer(); }
    }
}
