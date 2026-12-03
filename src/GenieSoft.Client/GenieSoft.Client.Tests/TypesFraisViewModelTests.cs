using System;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Section « Types de frais » de Paramètres &gt; Frais de scolarité (RAPPORT.md §100, Phase 1) : créer, renommer, supprimer (jamais utilisé) ou archiver
/// (utilisé), restaurer — avec le bon verbe, ce que l'action touche annoncé AVANT de confirmer, des droits contrôlés et aucun message technique.</summary>
[Collection("État applicatif statique séquentiel")]
public class TypesFraisViewModelTests : IDisposable
{
    public TypesFraisViewModelTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static async Task<(CadreFrais Cadre, TypesFraisViewModel Vm)> CreerAsync(Action<CadreFrais>? preparer = null)
    {
        var cadre = new CadreFrais();
        preparer?.Invoke(cadre);
        var vm = cadre.CreerTypes();
        await vm.ChargerAsync();
        return (cadre, vm);
    }

    private static void OuvrirSansDroits() => SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Utilisateur", ["autre.module"]);

    // ---------- Liste ----------

    [Fact]
    public async Task La_liste_place_les_types_de_GenieSoft_d_abord_et_range_les_archives_a_part()
    {
        var (_, vm) = await CreerAsync(c =>
        {
            c.Types.Ajouter("Cantine");
            c.Types.Ajouter("Frais de scolarité", systeme: true);
            c.Types.Ajouter("Transport", archive: true);
        });

        Assert.Equal(["Frais de scolarité", "Cantine"], vm.Types.Select(t => t.Nom));
        Assert.Equal(["Transport"], vm.Archives.Select(t => t.Nom));
        Assert.True(vm.ADesArchives);
        Assert.False(vm.AfficherListeArchives);
        Assert.Equal("Afficher les archivés (1)", vm.TexteBasculeArchives);

        vm.BasculerArchivesCommand.Execute(null);

        Assert.True(vm.AfficherListeArchives);
        Assert.Equal("Masquer les archivés", vm.TexteBasculeArchives);
    }

    [Fact]
    public async Task Chaque_ligne_dit_ce_qui_s_y_rattache_et_porte_le_bon_verbe()
    {
        var (cadre, vm) = await CreerAsync(c =>
        {
            var utilise = c.Types.Ajouter("Cantine");
            c.Types.Ajouter("Transport");
            c.Dependants.UsagesTypes[utilise.Id] = new DependantsFrais(12, 340);
        });

        var cantine = vm.Types.Single(t => t.Nom == "Cantine");
        var transport = vm.Types.Single(t => t.Nom == "Transport");

        Assert.Equal("12 tarifs et 340 échéanciers", cantine.UsageTexte);
        Assert.Equal("Archiver", cantine.RetraitTexte);
        Assert.Equal("Jamais utilisé", transport.UsageTexte);
        Assert.Equal("Supprimer", transport.RetraitTexte);
        Assert.Equal("Propre à votre établissement", cantine.OrigineTexte);
        Assert.NotNull(cadre);
    }

    [Fact]
    public async Task Une_liste_vide_le_dit()
    {
        var (_, vm) = await CreerAsync();

        Assert.True(vm.EstVide);
        Assert.False(vm.ADesArchives);
    }

    [Fact]
    public async Task Un_echec_de_chargement_verrouille_l_ajout_et_Reessayer_recharge()
    {
        var cadre = new CadreFrais { };
        cadre.Types.EchecLecture = new InvalidOperationException("SQLite Error 14: 'unable to open database file'");
        var vm = cadre.CreerTypes();
        await vm.ChargerAsync();

        Assert.True(vm.ChargementEchoue);
        Assert.Equal("Les types de frais n'ont pas pu être chargés sur ce poste.", vm.ErreurChargement);
        Assert.False(vm.PeutAjouter);
        Assert.False(vm.EstVide);

        cadre.Types.EchecLecture = null;
        cadre.Types.Ajouter("Cantine");
        await vm.ReessayerChargementCommand.ExecuteAsync(null);

        Assert.False(vm.ChargementEchoue);
        Assert.True(vm.PeutAjouter);
        Assert.Single(vm.Types);
    }

    [Fact]
    public async Task Deux_chargements_simultanes_ne_dupliquent_pas_les_lignes()
    {
        var (_, vm) = await CreerAsync(c => c.Types.Ajouter("Cantine"));

        await Task.WhenAll(vm.ChargerAsync(), vm.ChargerAsync(), vm.ChargerAsync());

        Assert.Single(vm.Types);
    }

    // ---------- Création ----------

    [Fact]
    public async Task Ajouter_cree_le_type_vide_le_champ_et_annonce_le_resultat()
    {
        var (cadre, vm) = await CreerAsync();
        vm.NouveauNom = "  Cantine  ";

        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.Equal("Cantine", Assert.Single(cadre.Types.Creations).Nom);
        Assert.Equal(string.Empty, vm.NouveauNom);
        Assert.Null(vm.NouveauNomErreur);
        Assert.Null(vm.MessageErreur);
        Assert.False(Assert.Single(cadre.Types.Creations).Obligatoire); // un obligatoire sans tarif est refusé : il naît facultatif
        Assert.Equal("Le type de frais « Cantine » est ajouté, facultatif. Fixez son tarif pour chaque niveau, puis rendez-le obligatoire pour le facturer à tous les élèves.", vm.MessageSucces);
        Assert.Equal(["Cantine"], vm.Types.Select(t => t.Nom));
    }

    [Fact]
    public async Task Un_nom_trop_court_est_signale_sous_le_champ_et_rien_n_est_cree()
    {
        var (cadre, vm) = await CreerAsync();
        vm.NouveauNom = "A";

        Assert.Equal("Le nom du type de frais doit comporter au moins 2 caractères.", vm.NouveauNomErreur);

        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.Empty(cadre.Types.Creations);
        Assert.Equal("Corrigez le nom signalé en rouge avant d'ajouter le type de frais.", vm.MessageErreur);
        Assert.Null(vm.MessageSucces);
    }

    [Fact]
    public async Task Un_doublon_est_signale_pendant_la_saisie_sans_tenir_compte_des_accents()
    {
        var (_, vm) = await CreerAsync(c => c.Types.Ajouter("Scolarité"));

        vm.NouveauNom = "SCOLARITE";

        Assert.Equal("Un type de frais équivalent existe déjà : « Scolarité ».", vm.NouveauNomErreur);
    }

    [Fact]
    public async Task Un_champ_vide_n_affiche_d_erreur_qu_au_moment_d_ajouter()
    {
        var (_, vm) = await CreerAsync();

        Assert.Null(vm.NouveauNomErreur);

        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.Equal("Le nom du type de frais est obligatoire (ex. « Scolarité »).", vm.NouveauNomErreur);
    }

    [Fact]
    public async Task Un_echec_technique_donne_le_message_de_l_option_sans_aucun_texte_technique()
    {
        var (cadre, vm) = await CreerAsync();
        cadre.Types.EchecEcriture = new InvalidOperationException("SQLite Error 14: 'unable to open database file'");
        vm.NouveauNom = "Cantine";

        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.Equal("Le type de frais n'a pas pu être enregistré sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.", vm.MessageErreur);
        Assert.DoesNotContain("SQLite", vm.MessageErreur);
        Assert.Null(vm.MessageSucces);
        Assert.Equal("Cantine", vm.NouveauNom);
    }

    [Fact]
    public async Task Un_refus_du_service_est_affiche_tel_quel_car_il_est_deja_ecrit_pour_l_utilisateur()
    {
        var (cadre, vm) = await CreerAsync();
        cadre.Types.EchecEcriture = new DomainException("Vous n'avez pas le droit de créer un type de frais. Demandez à un administrateur de le faire.");
        vm.NouveauNom = "Cantine";

        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.Equal("Vous n'avez pas le droit de créer un type de frais. Demandez à un administrateur de le faire.", vm.MessageErreur);
    }

    // ---------- Renommer ----------

    [Fact]
    public async Task Renommer_ouvre_la_modale_prerempli_l_enregistre_et_annonce_l_ancien_et_le_nouveau_nom()
    {
        var (cadre, vm) = await CreerAsync(c => c.Types.Ajouter("Scolarite"));
        var ligne = vm.Types.Single();
        cadre.Modale.Script = async modale =>
        {
            var m = Assert.IsType<RenommerElementFraisViewModel>(modale);
            Assert.Equal("Scolarite", m.Valeur);
            m.Valeur = "Scolarité";
            await m.EnregistrerCommand.ExecuteAsync(null);
        };

        await vm.RenommerCommand.ExecuteAsync(ligne);

        Assert.Equal((ligne.Id, "Scolarité"), Assert.Single(cadre.Types.Renommages));
        Assert.Equal("Le type de frais « Scolarite » s'appelle maintenant « Scolarité ».", vm.MessageSucces);
        Assert.Equal(["Scolarité"], vm.Types.Select(t => t.Nom));
    }

    [Fact]
    public async Task La_modale_de_renommage_refuse_un_nom_deja_pris_avant_d_appeler_le_service()
    {
        var (cadre, vm) = await CreerAsync(c =>
        {
            c.Types.Ajouter("Cantine");
            c.Types.Ajouter("Transport");
        });
        string? erreurAffichee = null;
        cadre.Modale.Script = async modale =>
        {
            var m = (RenommerElementFraisViewModel)modale;
            m.Valeur = "cantine";
            await m.EnregistrerCommand.ExecuteAsync(null);
            erreurAffichee = m.ValeurErreur;
        };

        await vm.RenommerCommand.ExecuteAsync(vm.Types.Single(t => t.Nom == "Transport"));

        Assert.Equal("Un type de frais équivalent existe déjà : « Cantine ».", erreurAffichee);
        Assert.Empty(cadre.Types.Renommages);
        Assert.Null(vm.MessageSucces);
    }

    [Fact]
    public async Task Un_echec_technique_du_renommage_est_dit_dans_la_modale_sans_texte_technique()
    {
        var (cadre, vm) = await CreerAsync(c => c.Types.Ajouter("Cantine"));
        cadre.Types.EchecEcriture = new InvalidOperationException("SQLite Error 5: 'database is locked'");
        string? messageAffiche = null;
        cadre.Modale.Script = async modale =>
        {
            var m = (RenommerElementFraisViewModel)modale;
            m.Valeur = "Restauration";
            await m.EnregistrerCommand.ExecuteAsync(null);
            messageAffiche = m.MessageErreur;
        };

        await vm.RenommerCommand.ExecuteAsync(vm.Types.Single());

        Assert.Equal("Le type de frais n'a pas pu être renommé sur ce poste. Rien n'a été modifié.", messageAffiche);
        Assert.Null(vm.MessageSucces);
    }

    [Fact]
    public async Task Un_type_fourni_par_GenieSoft_ne_se_renomme_ni_ne_se_retire()
    {
        var (cadre, vm) = await CreerAsync(c => c.Types.Ajouter("Frais de scolarité", systeme: true));
        var ligne = vm.Types.Single();

        await vm.RenommerCommand.ExecuteAsync(ligne);
        await vm.RetirerCommand.ExecuteAsync(ligne);

        Assert.False(ligne.PeutEtreModifie);
        Assert.Equal("Fourni par GénieSchool", ligne.OrigineTexte);
        Assert.Equal(0, cadre.Modale.NombreOuvertures);
        Assert.Empty(cadre.Modale.Confirmations);
    }

    // ---------- Supprimer ou archiver ----------

    [Fact]
    public async Task Supprimer_un_type_jamais_utilise_demande_confirmation_avec_le_bon_mot()
    {
        var (cadre, vm) = await CreerAsync(c => c.Types.Ajouter("Cantine"));
        var ligne = vm.Types.Single();
        cadre.Modale.ReponseConfirmation = true;

        await vm.RetirerCommand.ExecuteAsync(ligne);

        var confirmation = Assert.Single(cadre.Modale.Confirmations);
        Assert.Equal("Supprimer ce type de frais ?", confirmation.Titre);
        Assert.Equal("« Cantine » n'a jamais servi : il sera retiré de vos listes. En cas d'erreur, vous pourrez le restaurer depuis « Archivés ».", confirmation.Message);
        Assert.Equal("Supprimer", confirmation.TexteConfirmer);
        Assert.True(confirmation.Destructif);
        Assert.Equal([ligne.Id], cadre.Types.Archives);
        Assert.Equal("Le type de frais « Cantine » est supprimé.", vm.MessageSucces);
        Assert.Empty(vm.Types);
        Assert.Single(vm.Archives);
    }

    [Fact]
    public async Task Archiver_un_type_utilise_previent_des_tarifs_retires_avant_de_confirmer()
    {
        var (cadre, vm) = await CreerAsync(c =>
        {
            var utilise = c.Types.Ajouter("Cantine");
            c.Dependants.UsagesTypes[utilise.Id] = new DependantsFrais(12, 340);
        });
        cadre.Modale.ReponseConfirmation = true;

        await vm.RetirerCommand.ExecuteAsync(vm.Types.Single());

        var confirmation = Assert.Single(cadre.Modale.Confirmations);
        Assert.Equal("Archiver ce type de frais ?", confirmation.Titre);
        Assert.Equal(
            "« Cantine » est utilisé par 12 tarifs et 340 échéanciers. Il sera archivé : caché des listes, mais conservé dans l'historique des échéanciers déjà créés. Ses 12 tarifs seront retirés.",
            confirmation.Message);
        Assert.Equal("Archiver", confirmation.TexteConfirmer);
        Assert.Equal("Le type de frais « Cantine » est archivé ; ses 12 tarifs sont retirés.", vm.MessageSucces);
    }

    [Fact]
    public async Task Un_type_qui_n_a_qu_un_tarif_est_decrit_au_singulier()
    {
        var (cadre, vm) = await CreerAsync(c =>
        {
            var utilise = c.Types.Ajouter("Cantine");
            c.Dependants.UsagesTypes[utilise.Id] = new DependantsFrais(1, 0);
        });
        cadre.Modale.ReponseConfirmation = true;

        await vm.RetirerCommand.ExecuteAsync(vm.Types.Single());

        Assert.EndsWith("est utilisé par 1 tarif. Il sera archivé : caché des listes, mais conservé dans l'historique des échéanciers déjà créés. Son tarif sera retiré.",
            cadre.Modale.Confirmations.Single().Message);
        Assert.Equal("Le type de frais « Cantine » est archivé ; son tarif est retiré.", vm.MessageSucces);
    }

    [Fact]
    public async Task Un_type_utilise_seulement_par_des_echeanciers_s_archive_sans_retirer_de_tarif()
    {
        var (cadre, vm) = await CreerAsync(c =>
        {
            var utilise = c.Types.Ajouter("Cantine");
            c.Dependants.UsagesTypes[utilise.Id] = new DependantsFrais(0, 5);
        });
        cadre.Modale.ReponseConfirmation = true;

        await vm.RetirerCommand.ExecuteAsync(vm.Types.Single());

        Assert.DoesNotContain("tarif", cadre.Modale.Confirmations.Single().Message.Replace("échéanciers", string.Empty));
        Assert.Equal("Le type de frais « Cantine » est archivé.", vm.MessageSucces);
    }

    [Fact]
    public async Task Refuser_la_confirmation_ne_change_rien()
    {
        var (cadre, vm) = await CreerAsync(c => c.Types.Ajouter("Cantine"));
        cadre.Modale.ReponseConfirmation = false;

        await vm.RetirerCommand.ExecuteAsync(vm.Types.Single());

        Assert.Empty(cadre.Types.Archives);
        Assert.Null(vm.MessageSucces);
        Assert.Null(vm.MessageErreur);
        Assert.Single(vm.Types);
    }

    [Fact]
    public async Task Ce_qui_se_rattache_a_un_type_est_relu_au_moment_d_agir()
    {
        var (cadre, vm) = await CreerAsync(c => c.Types.Ajouter("Cantine"));
        var ligne = vm.Types.Single();
        Assert.Equal("Supprimer", ligne.RetraitTexte);

        // Un tarif apparaît après l'affichage de la liste (autre section, autre poste synchronisé…).
        cadre.Dependants.UsagesTypes[ligne.Id] = new DependantsFrais(3, 0);
        cadre.Modale.ReponseConfirmation = false;
        await vm.RetirerCommand.ExecuteAsync(ligne);

        var confirmation = Assert.Single(cadre.Modale.Confirmations);
        Assert.Equal("Archiver ce type de frais ?", confirmation.Titre);
        Assert.Contains("utilisé par 3 tarifs", confirmation.Message);
    }

    [Fact]
    public async Task Un_echec_au_retrait_donne_le_message_de_l_option()
    {
        var (cadre, vm) = await CreerAsync(c => c.Types.Ajouter("Cantine"));
        cadre.Dependants.Echec = new InvalidOperationException("SQLite Error 14: 'unable to open database file'");

        await vm.RetirerCommand.ExecuteAsync(vm.Types.Single());

        Assert.Equal("Le type de frais n'a pas pu être retiré de vos listes. Rien n'a été modifié.", vm.MessageErreur);
        Assert.DoesNotContain("SQLite", vm.MessageErreur);
    }

    // ---------- Restaurer ----------

    [Fact]
    public async Task Restaurer_un_type_archive_le_remet_en_liste_et_previent_que_ses_tarifs_ne_reviennent_pas()
    {
        var (cadre, vm) = await CreerAsync(c => c.Types.Ajouter("Transport", archive: true));
        var ligne = vm.Archives.Single();

        await vm.RestaurerCommand.ExecuteAsync(ligne);

        Assert.Equal([ligne.Id], cadre.Types.Restaurations);
        Assert.Equal("Le type de frais « Transport » est de nouveau disponible. Ses anciens tarifs n'ont pas été rétablis : fixez-les dans l'onglet Tarifs.", vm.MessageSucces);
        Assert.Equal(["Transport"], vm.Types.Select(t => t.Nom));
        Assert.Empty(vm.Archives);
    }

    [Fact]
    public async Task Un_echec_de_restauration_affiche_le_motif_donne_par_le_service()
    {
        var (cadre, vm) = await CreerAsync(c => c.Types.Ajouter("Cantine", archive: true));
        cadre.Types.EchecEcriture = new DomainException("« Cantine » ne peut pas être restauré. Un type de frais équivalent existe déjà : « Cantine ».");

        await vm.RestaurerCommand.ExecuteAsync(vm.Archives.Single());

        Assert.Equal("« Cantine » ne peut pas être restauré. Un type de frais équivalent existe déjà : « Cantine ».", vm.MessageErreur);
        Assert.Null(vm.MessageSucces);
    }

    // ---------- Droits ----------

    [Fact]
    public async Task Sans_les_droits_les_actions_sont_refusees_avec_un_message_clair_et_rien_n_est_ecrit()
    {
        var (cadre, vm) = await CreerAsync(c =>
        {
            c.Types.Ajouter("Cantine");
            c.Types.Ajouter("Transport", archive: true);
        });
        OuvrirSansDroits();

        Assert.True(vm.EstEnLectureSeule);
        Assert.False(vm.PeutCreer);
        Assert.False(vm.PeutAjouter);

        await vm.RenommerCommand.ExecuteAsync(vm.Types.Single());
        Assert.Equal("Vous n'avez pas le droit de renommer un type de frais. Demandez à un administrateur de le faire.", vm.MessageErreur);

        await vm.RetirerCommand.ExecuteAsync(vm.Types.Single());
        Assert.Equal("Vous n'avez pas le droit de supprimer un type de frais. Demandez à un administrateur de le faire.", vm.MessageErreur);

        await vm.RestaurerCommand.ExecuteAsync(vm.Archives.Single());
        Assert.Equal("Vous n'avez pas le droit de restaurer un type de frais. Demandez à un administrateur de le faire.", vm.MessageErreur);

        vm.NouveauNom = "Nouveau";
        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.Empty(cadre.Types.Creations);
        Assert.Empty(cadre.Types.Renommages);
        Assert.Empty(cadre.Types.Archives);
        Assert.Empty(cadre.Types.Restaurations);
        Assert.Equal(0, cadre.Modale.NombreOuvertures);
    }

    [Fact]
    public async Task Avec_les_droits_de_l_administrateur_tout_est_permis()
    {
        var (_, vm) = await CreerAsync();
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Admin", [CodesPermission.TypeFraisCreer, CodesPermission.TypeFraisArchiver]);

        Assert.True(vm.PeutCreer);
        Assert.True(vm.PeutArchiver);
        Assert.False(vm.EstEnLectureSeule);
        Assert.True(vm.PeutAjouter);
    }

    // ---------- Payé à chaque période / une seule fois par an ----------

    [Fact]
    public async Task Ajouter_un_type_paye_une_fois_par_an_transmet_le_choix()
    {
        var (cadre, vm) = await CreerAsync();

        vm.NouveauNom = "Tenue";
        vm.ChoisirRecurrenceCommand.Execute(false);
        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.False(Assert.Single(cadre.Types.Creations).Recurrent);
        Assert.Equal("Payé une seule fois par an", Assert.Single(vm.Types).RecurrenceTexte);
        Assert.True(vm.NouveauRecurrent);
    }

    [Fact]
    public async Task Par_defaut_un_nouveau_type_est_paye_a_chaque_periode()
    {
        var (cadre, vm) = await CreerAsync();

        vm.NouveauNom = "Cantine";
        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.True(Assert.Single(cadre.Types.Creations).Recurrent);
    }

    [Fact]
    public async Task Changer_la_recurrence_d_un_type_existant()
    {
        var (cadre, vm) = await CreerAsync(c => c.Types.Ajouter("Inscription"));

        await vm.ChangerRecurrenceCommand.ExecuteAsync(vm.Types.Single());

        var (_, recurrent) = Assert.Single(cadre.Types.Recurrences);
        Assert.False(recurrent);
        Assert.Equal("Payé une seule fois par an", vm.Types.Single().RecurrenceTexte);
        Assert.Contains("une seule fois par an", vm.MessageSucces);
    }

    [Fact]
    public async Task La_recurrence_d_un_type_GenieSoft_ne_se_change_pas()
    {
        var (cadre, vm) = await CreerAsync(c => c.Types.Ajouter("Scolarité", systeme: true));

        await vm.ChangerRecurrenceCommand.ExecuteAsync(vm.Types.Single());

        Assert.Empty(cadre.Types.Recurrences);
    }

    // ---------- Catégorie (Finances, Travail 2c) ----------

    [Fact]
    public async Task Rendre_obligatoire_annonce_les_frais_factures_et_change_le_badge()
    {
        var (cadre, vm) = await CreerAsync();
        cadre.Types.Ajouter("Cantine", obligatoire: false);
        await vm.ChargerAsync();
        cadre.Types.FacturesParCategorie = 12;
        var ligne = Assert.Single(vm.Types, t => t.Nom == "Cantine");
        Assert.Equal("Facultatif", ligne.CategorieTexte);

        await vm.ChangerCategorieCommand.ExecuteAsync(ligne);

        Assert.Equal("« Cantine » est maintenant obligatoire : 12 frais ont été facturés aux élèves déjà inscrits.", vm.MessageSucces);
        Assert.Equal("Obligatoire", Assert.Single(vm.Types, t => t.Nom == "Cantine").CategorieTexte);
    }

    [Fact]
    public async Task Le_refus_d_un_obligatoire_sans_tarif_s_affiche_tel_quel()
    {
        var (cadre, vm) = await CreerAsync();
        cadre.Types.Ajouter("Cantine", obligatoire: false);
        await vm.ChargerAsync();
        cadre.Types.EchecEcriture = new GenieSoft.Domain.Exceptions.DomainException("Ce frais obligatoire n'a aucun tarif : ajoutez au moins un niveau.");

        await vm.ChangerCategorieCommand.ExecuteAsync(Assert.Single(vm.Types, t => t.Nom == "Cantine"));

        Assert.Equal("Ce frais obligatoire n'a aucun tarif : ajoutez au moins un niveau.", vm.MessageErreur);
    }
}
