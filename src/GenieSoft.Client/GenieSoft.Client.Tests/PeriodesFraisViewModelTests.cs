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

/// <summary>Section « Périodes » de Paramètres &gt; Frais de scolarité (RAPPORT.md §100, Phase 1) : mêmes principes que les types de frais, au féminin — créer sans
/// jamais saisir de code, renommer, supprimer ou archiver, restaurer.</summary>
[Collection("État applicatif statique séquentiel")]
public class PeriodesFraisViewModelTests : IDisposable
{
    public PeriodesFraisViewModelTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static async Task<(CadreFrais Cadre, PeriodesFraisViewModel Vm)> CreerAsync(Action<CadreFrais>? preparer = null)
    {
        var cadre = new CadreFrais();
        preparer?.Invoke(cadre);
        var vm = cadre.CreerPeriodes();
        await vm.ChargerAsync();
        return (cadre, vm);
    }

    [Fact]
    public async Task La_liste_est_alphabetique_et_les_periodes_archivees_sont_a_part()
    {
        var (_, vm) = await CreerAsync(c =>
        {
            c.Periodes.Ajouter("Trimestre 2");
            c.Periodes.Ajouter("Annuel", systeme: true);
            c.Periodes.Ajouter("Trimestre 1");
            c.Periodes.Ajouter("Mensuel", archive: true);
        });

        Assert.Equal(["Annuel", "Trimestre 1", "Trimestre 2"], vm.Periodes.Select(p => p.Libelle));
        Assert.Equal(["Mensuel"], vm.Archives.Select(p => p.Libelle));
        Assert.Equal("Afficher les archivées (1)", vm.TexteBasculeArchives);
        Assert.Equal("Fournie par GénieSchool", vm.Periodes[0].OrigineTexte);
    }

    [Fact]
    public async Task Ajouter_cree_la_periode_sans_jamais_saisir_de_code_et_annonce_le_resultat()
    {
        var (cadre, vm) = await CreerAsync();
        vm.NouveauLibelle = "  Trimestre 1  ";

        await vm.AjouterCommand.ExecuteAsync(null);

        var creation = Assert.Single(cadre.Periodes.Creations);
        Assert.Equal(string.Empty, creation.Code);
        Assert.Equal("Trimestre 1", creation.Libelle);
        Assert.Equal(string.Empty, vm.NouveauLibelle);
        Assert.Equal("La période « Trimestre 1 » est ajoutée. Vous pouvez maintenant lui fixer un tarif pour chaque niveau.", vm.MessageSucces);
        Assert.Null(vm.NouveauLibelleErreur);
    }

    [Fact]
    public async Task Un_doublon_est_signale_pendant_la_saisie()
    {
        var (_, vm) = await CreerAsync(c => c.Periodes.Ajouter("Trimestre 1"));

        vm.NouveauLibelle = "trimestre1";

        Assert.Equal("Une période équivalente existe déjà : « Trimestre 1 ».", vm.NouveauLibelleErreur);
    }

    [Fact]
    public async Task Un_champ_vide_ne_cree_rien_et_le_dit_avec_un_exemple()
    {
        var (cadre, vm) = await CreerAsync();

        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.Equal("Le nom de la période est obligatoire (ex. « Trimestre 1 »).", vm.NouveauLibelleErreur);
        Assert.Equal("Corrigez le nom signalé en rouge avant d'ajouter la période.", vm.MessageErreur);
        Assert.Empty(cadre.Periodes.Creations);
    }

    [Fact]
    public async Task Un_echec_technique_donne_le_message_de_l_option_sans_texte_technique()
    {
        var (cadre, vm) = await CreerAsync();
        cadre.Periodes.EchecEcriture = new InvalidOperationException("SQLite Error 14: 'unable to open database file'");
        vm.NouveauLibelle = "Trimestre 1";

        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.Equal("La période n'a pas pu être enregistrée sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.", vm.MessageErreur);
        Assert.DoesNotContain("SQLite", vm.MessageErreur);
    }

    [Fact]
    public async Task Renommer_enregistre_et_annonce_l_ancien_et_le_nouveau_nom()
    {
        var (cadre, vm) = await CreerAsync(c => c.Periodes.Ajouter("Trimestre un"));
        var ligne = vm.Periodes.Single();
        cadre.Modale.Script = async modale =>
        {
            var m = Assert.IsType<RenommerElementFraisViewModel>(modale);
            m.Valeur = "Trimestre 1";
            await m.EnregistrerCommand.ExecuteAsync(null);
        };

        await vm.RenommerCommand.ExecuteAsync(ligne);

        Assert.Equal((ligne.Id, "Trimestre 1"), Assert.Single(cadre.Periodes.Renommages));
        Assert.Equal("La période « Trimestre un » s'appelle maintenant « Trimestre 1 ».", vm.MessageSucces);
    }

    [Fact]
    public async Task Une_periode_fournie_par_GenieSoft_ne_se_renomme_ni_ne_se_retire()
    {
        var (cadre, vm) = await CreerAsync(c => c.Periodes.Ajouter("Annuel", systeme: true));
        var ligne = vm.Periodes.Single();

        await vm.RenommerCommand.ExecuteAsync(ligne);
        await vm.RetirerCommand.ExecuteAsync(ligne);

        Assert.False(ligne.PeutEtreModifiee);
        Assert.Equal(0, cadre.Modale.NombreOuvertures);
        Assert.Empty(cadre.Modale.Confirmations);
    }

    [Fact]
    public async Task Supprimer_une_periode_jamais_utilisee_le_dit_avec_les_mots_justes()
    {
        var (cadre, vm) = await CreerAsync(c => c.Periodes.Ajouter("Mensuel"));
        cadre.Modale.ReponseConfirmation = true;

        await vm.RetirerCommand.ExecuteAsync(vm.Periodes.Single());

        var confirmation = Assert.Single(cadre.Modale.Confirmations);
        Assert.Equal("Supprimer cette période ?", confirmation.Titre);
        Assert.Equal("« Mensuel » n'a jamais servi : elle sera retirée de vos listes. En cas d'erreur, vous pourrez la restaurer depuis « Archivées ».", confirmation.Message);
        Assert.Equal("La période « Mensuel » est supprimée.", vm.MessageSucces);
    }

    [Fact]
    public async Task Archiver_une_periode_utilisee_previent_des_tarifs_retires()
    {
        var (cadre, vm) = await CreerAsync(c =>
        {
            var utilisee = c.Periodes.Ajouter("Trimestre 1");
            c.Dependants.UsagesPeriodes[utilisee.Id] = new DependantsFrais(3, 40);
        });
        cadre.Modale.ReponseConfirmation = true;

        await vm.RetirerCommand.ExecuteAsync(vm.Periodes.Single());

        var confirmation = Assert.Single(cadre.Modale.Confirmations);
        Assert.Equal("Archiver cette période ?", confirmation.Titre);
        Assert.Equal(
            "« Trimestre 1 » est utilisée par 3 tarifs et 40 échéanciers. Elle sera archivée : cachée des listes, mais conservée dans l'historique des échéanciers déjà créés. Ses 3 tarifs seront retirés.",
            confirmation.Message);
        Assert.Equal("La période « Trimestre 1 » est archivée ; ses 3 tarifs sont retirés.", vm.MessageSucces);
    }

    [Fact]
    public async Task Restaurer_une_periode_la_remet_en_liste_et_previent_que_ses_tarifs_ne_reviennent_pas()
    {
        var (cadre, vm) = await CreerAsync(c => c.Periodes.Ajouter("Mensuel", archive: true));
        var ligne = vm.Archives.Single();

        await vm.RestaurerCommand.ExecuteAsync(ligne);

        Assert.Equal([ligne.Id], cadre.Periodes.Restaurations);
        Assert.Equal("La période « Mensuel » est de nouveau disponible. Ses anciens tarifs n'ont pas été rétablis : fixez-les dans l'onglet Tarifs.", vm.MessageSucces);
        Assert.Equal(["Mensuel"], vm.Periodes.Select(p => p.Libelle));
    }

    [Fact]
    public async Task Un_echec_de_restauration_affiche_le_motif_donne_par_le_service()
    {
        var (cadre, vm) = await CreerAsync(c => c.Periodes.Ajouter("Mensuel", archive: true));
        cadre.Periodes.EchecEcriture = new DomainException("« Mensuel » ne peut pas être restaurée. Une période équivalente existe déjà : « Mensuel ».");

        await vm.RestaurerCommand.ExecuteAsync(vm.Archives.Single());

        Assert.Equal("« Mensuel » ne peut pas être restaurée. Une période équivalente existe déjà : « Mensuel ».", vm.MessageErreur);
    }

    [Fact]
    public async Task Sans_les_droits_les_actions_sont_refusees_avec_un_message_clair_et_rien_n_est_ecrit()
    {
        var (cadre, vm) = await CreerAsync(c =>
        {
            c.Periodes.Ajouter("Trimestre 1");
            c.Periodes.Ajouter("Mensuel", archive: true);
        });
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Utilisateur", ["autre.module"]);

        Assert.True(vm.EstEnLectureSeule);

        await vm.RenommerCommand.ExecuteAsync(vm.Periodes.Single());
        Assert.Equal("Vous n'avez pas le droit de renommer une période de frais. Demandez à un administrateur de le faire.", vm.MessageErreur);

        await vm.RetirerCommand.ExecuteAsync(vm.Periodes.Single());
        Assert.Equal("Vous n'avez pas le droit de supprimer une période de frais. Demandez à un administrateur de le faire.", vm.MessageErreur);

        await vm.RestaurerCommand.ExecuteAsync(vm.Archives.Single());
        Assert.Equal("Vous n'avez pas le droit de restaurer une période de frais. Demandez à un administrateur de le faire.", vm.MessageErreur);

        vm.NouveauLibelle = "Nouvelle";
        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.Empty(cadre.Periodes.Creations);
        Assert.Empty(cadre.Periodes.Archives);
        Assert.Equal(0, cadre.Modale.NombreOuvertures);
    }

    [Fact]
    public async Task Un_echec_de_chargement_est_signale_et_verrouille_l_ajout()
    {
        var cadre = new CadreFrais();
        cadre.Periodes.EchecLecture = new InvalidOperationException("SQLite Error 14: 'unable to open database file'");
        var vm = cadre.CreerPeriodes();
        await vm.ChargerAsync();

        Assert.True(vm.ChargementEchoue);
        Assert.Equal("Les périodes n'ont pas pu être chargées sur ce poste.", vm.ErreurChargement);
        Assert.False(vm.PeutAjouter);
    }

    [Fact]
    public async Task Deux_chargements_simultanes_ne_dupliquent_pas_les_lignes()
    {
        var (_, vm) = await CreerAsync(c => c.Periodes.Ajouter("Annuel"));

        await Task.WhenAll(vm.ChargerAsync(), vm.ChargerAsync(), vm.ChargerAsync());

        Assert.Single(vm.Periodes);
    }
}
