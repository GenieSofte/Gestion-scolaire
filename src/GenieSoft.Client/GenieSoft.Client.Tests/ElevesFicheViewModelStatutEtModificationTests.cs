using System;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Archiver / Réactiver et Modifier depuis la Fiche Élève (RAPPORT.md §106). Reprend, sur la nouvelle implémentation, les cas des anciens tests (statut inactif de code personnalisé,
/// absence de statut, réactivation) et ajoute : motif obligatoire, droit, messages de succès et d'échec, et la régression du défaut B7 (la fiche restait figée sur l'ancienne identité après
/// « Modifier », et une seconde modification pouvait écraser la première).</summary>
[Collection("État applicatif statique séquentiel")]
public class ElevesFicheViewModelStatutEtModificationTests
{
    private static readonly string[] DroitsStatut = [CodesPermission.EleveChangerStatut];
    private static readonly string[] DroitsModifier = [CodesPermission.EleveModifier];

    private static void FermerModalesRestantes()
    {
        if (ServiceModal.Instance.ModalActif is ArchiverEleveViewModel archiver) archiver.AnnulerCommand.Execute(null);
        if (ServiceModal.Instance.ModalActif is ModifierEleveViewModel modifier) modifier.AnnulerCommand.Execute(null);
    }

    // ----- Archiver -----

    [Fact]
    public async Task Archiver_ouvre_une_modale_avec_motif_obligatoire_puis_confirme_l_archivage()
    {
        try
        {
            var transfere = FicheEleveFabrique.StatutInactif("TRANSFERE", "Transféré");
            var abandon = FicheEleveFabrique.StatutInactif("ABANDON", "Abandon");
            var (vm, service, eleves, dto) = await FicheEleveFabrique.CreerAsync(
                s => s.Resume = new ResumeAvantArchivage("3ème A", 45000m),
                statuts: [FicheEleveFabrique.StatutActif(), transfere, abandon], permissions: DroitsStatut);
            eleves.ApresChangementStatut = (_, _) => service.Eleve = dto with { Actif = false };
            service.Statut = new StatutDossier(transfere.Id, "Transféré", false, DateTime.UtcNow, []);

            var tache = vm.BasculerActifCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ArchiverEleveViewModel>(ServiceModal.Instance.ModalActif);

            // Les constats viennent de la base : la classe et le solde restant dû, jamais supposés.
            Assert.Equal("Archiver Awa Kader", modale.Titre);
            Assert.Equal(["Classe actuelle : 3ème A.", "Il reste 45 000 FCFA à régler : l'archivage n'annule pas cette somme."], modale.Constats);
            Assert.Equal(2, modale.Motifs.Count);

            // Deux motifs possibles : rien n'est présélectionné, le choix est volontaire.
            Assert.Null(modale.MotifSelectionne);
            await modale.ConfirmerCommand.ExecuteAsync(null);
            Assert.Equal("Choisissez un motif d'archivage.", modale.MotifErreur);
            Assert.Empty(eleves.ChangementsStatut);

            modale.MotifSelectionne = transfere;
            await modale.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal((dto.Id, transfere.Id), Assert.Single(eleves.ChangementsStatut));
            Assert.Equal("Le dossier de Awa Kader a été archivé (motif : Transféré). Il peut être réactivé à tout moment.", vm.MessageConfirmation);
            Assert.Null(vm.MessageEchec);
            Assert.False(vm.ActifAffiche);
            Assert.Equal("Transféré", vm.StatutAffiche);
        }
        finally { FermerModalesRestantes(); FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Un_seul_motif_possible_est_preselectionne()
    {
        try
        {
            var transfere = FicheEleveFabrique.StatutInactif("TRANSFERE", "Transféré");
            var (vm, _, eleves, _) = await FicheEleveFabrique.CreerAsync(statuts: [FicheEleveFabrique.StatutActif(), transfere], permissions: DroitsStatut);

            var tache = vm.BasculerActifCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ArchiverEleveViewModel>(ServiceModal.Instance.ModalActif);
            Assert.Same(transfere, modale.MotifSelectionne);
            await modale.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal(transfere.Id, Assert.Single(eleves.ChangementsStatut).StatutId);
        }
        finally { FermerModalesRestantes(); FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Annuler_la_modale_ne_change_rien_et_n_annonce_rien()
    {
        try
        {
            var (vm, _, eleves, _) = await FicheEleveFabrique.CreerAsync(
                statuts: [FicheEleveFabrique.StatutActif(), FicheEleveFabrique.StatutInactif()], permissions: DroitsStatut);

            var tache = vm.BasculerActifCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ArchiverEleveViewModel>(ServiceModal.Instance.ModalActif);
            modale.AnnulerCommand.Execute(null);
            await tache;

            Assert.Empty(eleves.ChangementsStatut);
            Assert.Null(vm.MessageConfirmation);
            Assert.Null(vm.MessageEchec);
            Assert.True(vm.ActifAffiche);
        }
        finally { FermerModalesRestantes(); FicheEleveFabrique.Nettoyer(); }
    }

    /// <summary>Même défaut que celui corrigé le 2026-10-02 : le statut inactif d'un établissement s'appelle « Suspendu », pas « INACTIF ».</summary>
    [Fact]
    public async Task Le_motif_peut_etre_n_importe_quel_statut_inactif_de_code_personnalise()
    {
        try
        {
            var suspendu = new StatutEleveApiDto(Guid.NewGuid(), "SUSPENDU", "Suspendu", false, false);
            var (vm, _, eleves, _) = await FicheEleveFabrique.CreerAsync(statuts: [FicheEleveFabrique.StatutActif("ADMIS", "Admis"), suspendu], permissions: DroitsStatut);

            var tache = vm.BasculerActifCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ArchiverEleveViewModel>(ServiceModal.Instance.ModalActif);
            await modale.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal(suspendu.Id, Assert.Single(eleves.ChangementsStatut).StatutId);
        }
        finally { FermerModalesRestantes(); FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Sans_statut_inactif_configure_l_archivage_echoue_avec_un_message_qui_dit_quoi_faire()
    {
        try
        {
            var (vm, _, eleves, _) = await FicheEleveFabrique.CreerAsync(statuts: [FicheEleveFabrique.StatutActif()], permissions: DroitsStatut);

            await vm.BasculerActifCommand.ExecuteAsync(null);

            Assert.Null(ServiceModal.Instance.ModalActif);
            Assert.Equal(
                "Awa Kader n'a pas pu être archivé : aucun statut inactif n'est configuré. Ajoutez-en un dans Paramètres > Académique > Statuts des élèves.",
                vm.MessageEchec);
            Assert.Empty(eleves.ChangementsStatut);
            Assert.True(vm.ActifAffiche);
        }
        finally { FermerModalesRestantes(); FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Un_echec_pendant_l_archivage_reste_dans_la_modale_avec_un_message_sans_detail_technique()
    {
        try
        {
            var (vm, _, eleves, _) = await FicheEleveFabrique.CreerAsync(
                statuts: [FicheEleveFabrique.StatutActif(), FicheEleveFabrique.StatutInactif()], permissions: DroitsStatut);
            eleves.EchecChangementStatut = new InvalidOperationException("SQLite Error 5: 'database is locked'");

            _ = vm.BasculerActifCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ArchiverEleveViewModel>(ServiceModal.Instance.ModalActif);
            await modale.ConfirmerCommand.ExecuteAsync(null);

            Assert.Equal("L'archivage de Awa Kader n'a pas abouti. Aucune modification n'a été enregistrée. Réessayez.", modale.MessageErreur);
            Assert.DoesNotContain("SQLite", modale.MessageErreur);
            Assert.False(modale.EstEnCours);
            Assert.Null(vm.MessageConfirmation);
        }
        finally { FermerModalesRestantes(); FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Un_refus_du_service_est_montre_tel_quel_dans_la_modale_car_il_est_ecrit_pour_l_utilisateur()
    {
        try
        {
            var (vm, _, eleves, _) = await FicheEleveFabrique.CreerAsync(
                statuts: [FicheEleveFabrique.StatutActif(), FicheEleveFabrique.StatutInactif()], permissions: DroitsStatut);
            eleves.EchecChangementStatut = new DomainException("Élève introuvable.");

            _ = vm.BasculerActifCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ArchiverEleveViewModel>(ServiceModal.Instance.ModalActif);
            await modale.ConfirmerCommand.ExecuteAsync(null);

            Assert.Equal("Impossible d'archiver Awa Kader : Élève introuvable.", modale.MessageErreur);
        }
        finally { FermerModalesRestantes(); FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Sans_le_droit_de_changer_le_statut_ni_archivage_ni_modale()
    {
        try
        {
            var (vm, _, eleves, _) = await FicheEleveFabrique.CreerAsync(
                statuts: [FicheEleveFabrique.StatutActif(), FicheEleveFabrique.StatutInactif()], permissions: []);

            await vm.BasculerActifCommand.ExecuteAsync(null);

            Assert.Null(ServiceModal.Instance.ModalActif);
            Assert.Equal("Vous n'avez pas le droit d'archiver un élève. Demandez à un administrateur de le faire.", vm.MessageEchec);
            Assert.Empty(eleves.ChangementsStatut);
        }
        finally { FermerModalesRestantes(); FicheEleveFabrique.Nettoyer(); }
    }

    // ----- Réactiver -----

    [Fact]
    public async Task Reactiver_met_a_jour_le_statut_affiche_et_annonce_le_succes()
    {
        try
        {
            var actif = FicheEleveFabrique.StatutActif("ACTIF", "Actif");
            var (vm, service, eleves, dto) = await FicheEleveFabrique.CreerAsync(actif: false, statuts: [actif], permissions: DroitsStatut);
            service.Statut = new StatutDossier(Guid.NewGuid(), "Transféré", false, DateTime.UtcNow, []);
            await vm.Statut.ChargerAsync();
            Assert.False(vm.ActifAffiche);
            Assert.Equal("Transféré", vm.StatutAffiche);

            eleves.ApresChangementStatut = (_, _) =>
            {
                service.Eleve = dto with { Actif = true };
                service.Statut = new StatutDossier(actif.Id, "Actif", true, DateTime.UtcNow, []);
            };
            await vm.BasculerActifCommand.ExecuteAsync(null);

            Assert.Equal(actif.Id, Assert.Single(eleves.ChangementsStatut).StatutId);
            Assert.Equal("Le dossier de Awa Kader est de nouveau actif.", vm.MessageConfirmation);
            Assert.True(vm.ActifAffiche);
            Assert.Equal("Actif", vm.StatutAffiche);
            Assert.Null(ServiceModal.Instance.ModalActif);
        }
        finally { FermerModalesRestantes(); FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Reactiver_sans_statut_actif_configure_echoue_proprement()
    {
        try
        {
            var (vm, _, eleves, _) = await FicheEleveFabrique.CreerAsync(actif: false, statuts: [FicheEleveFabrique.StatutInactif()], permissions: DroitsStatut);

            await vm.BasculerActifCommand.ExecuteAsync(null);

            Assert.Equal(
                "Awa Kader n'a pas pu être réactivé : aucun statut actif n'est configuré. Ajoutez-en un dans Paramètres > Académique > Statuts des élèves.",
                vm.MessageEchec);
            Assert.Empty(eleves.ChangementsStatut);
        }
        finally { FermerModalesRestantes(); FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Un_echec_de_reactivation_donne_un_message_clair_sans_detail_technique()
    {
        try
        {
            var (vm, _, eleves, _) = await FicheEleveFabrique.CreerAsync(actif: false, statuts: [FicheEleveFabrique.StatutActif()], permissions: DroitsStatut);
            eleves.EchecChangementStatut = new InvalidOperationException("NullReferenceException à la ligne 42");

            await vm.BasculerActifCommand.ExecuteAsync(null);

            Assert.Equal("La réactivation de Awa Kader n'a pas abouti. Aucune modification n'a été enregistrée. Réessayez.", vm.MessageEchec);
            Assert.DoesNotContain("NullReference", vm.MessageEchec);
            Assert.Null(vm.MessageConfirmation);
        }
        finally { FermerModalesRestantes(); FicheEleveFabrique.Nettoyer(); }
    }

    // ----- Modifier -----

    [Fact]
    public async Task Modifier_relit_le_dossier_et_annonce_le_succes_adresse_comprise()
    {
        try
        {
            var (vm, service, eleves, dto) = await FicheEleveFabrique.CreerAsync(permissions: DroitsModifier);
            eleves.ApresModification = (_, r) =>
                service.Eleve = dto with { Prenom = r.Prenom, Nom = r.Nom, Adresse = r.Adresse, DateNaissance = r.DateNaissance, Sexe = r.Sexe };

            var tache = vm.ModifierCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ModifierEleveViewModel>(ServiceModal.Instance.ModalActif);
            Assert.Equal("Quartier Boukoki, Niamey", modale.Adresse);
            modale.Prenom = "Fatouma";
            modale.Nom = "Alio";
            modale.Adresse = "Quartier Koira Kano, Niamey";
            await modale.EnregistrerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal("Fatouma Alio", vm.NomAffiche);
            Assert.Equal("FA", vm.InitialesAffichees);
            Assert.Equal("Quartier Koira Kano, Niamey", vm.AdresseAffichee);
            Assert.Equal(["Élèves", "Fatouma Alio"], Array.ConvertAll(vm.FilAriane.ToArray(), m => m.Texte));
            Assert.Equal("Le dossier de Fatouma Alio a été mis à jour.", vm.MessageConfirmation);
        }
        finally { FermerModalesRestantes(); FicheEleveFabrique.Nettoyer(); }
    }

    /// <summary>Régression du défaut B7 du §105 : la seconde ouverture de « Modifier » partait des ANCIENNES valeurs, et enregistrer en ne changeant qu'un champ écrasait la modification précédente.</summary>
    [Fact]
    public async Task Une_seconde_modification_part_des_valeurs_deja_modifiees_et_n_ecrase_pas_la_premiere()
    {
        try
        {
            var (vm, service, eleves, dto) = await FicheEleveFabrique.CreerAsync(permissions: DroitsModifier);
            eleves.ApresModification = (_, r) => service.Eleve = service.Eleve! with
            {
                Prenom = r.Prenom, Nom = r.Nom, Adresse = r.Adresse, DateNaissance = r.DateNaissance, Sexe = r.Sexe,
                LieuNaissance = r.LieuNaissance, EtablissementPrecedent = r.EtablissementPrecedent,
            };

            var premiere = vm.ModifierCommand.ExecuteAsync(null);
            var modale1 = Assert.IsType<ModifierEleveViewModel>(ServiceModal.Instance.ModalActif);
            modale1.Nom = "Alio";
            await modale1.EnregistrerCommand.ExecuteAsync(null);
            await premiere;

            var seconde = vm.ModifierCommand.ExecuteAsync(null);
            var modale2 = Assert.IsType<ModifierEleveViewModel>(ServiceModal.Instance.ModalActif);
            Assert.Equal("Alio", modale2.Nom); // l'ancienne version affichait encore « Kader »
            modale2.Adresse = "Quartier Koira Kano";
            await modale2.EnregistrerCommand.ExecuteAsync(null);
            await seconde;

            Assert.Equal(2, eleves.Modifications.Count);
            Assert.Equal("Alio", eleves.Modifications[1].Requete.Nom);
            Assert.Equal("Awa Alio", vm.NomAffiche);
            Assert.Equal(dto.Id, eleves.Modifications[1].EleveId);
        }
        finally { FermerModalesRestantes(); FicheEleveFabrique.Nettoyer(); }
    }

    [Fact]
    public async Task Annuler_la_modification_ne_change_rien()
    {
        try
        {
            var (vm, _, eleves, _) = await FicheEleveFabrique.CreerAsync(permissions: DroitsModifier);

            var tache = vm.ModifierCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ModifierEleveViewModel>(ServiceModal.Instance.ModalActif);
            modale.AnnulerCommand.Execute(null);
            await tache;

            Assert.Empty(eleves.Modifications);
            Assert.Null(vm.MessageConfirmation);
            Assert.Equal("Awa Kader", vm.NomAffiche);
        }
        finally { FermerModalesRestantes(); FicheEleveFabrique.Nettoyer(); }
    }
}
