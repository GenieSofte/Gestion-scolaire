using System;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Sections « Statuts des élèves » et « Statuts des enseignants » de Paramètres &gt; Académique (RAPPORT.md §96, Phase 1) : un seul
/// composant pour les deux, code dérivé du libellé, choix « dans / hors effectifs » avec sa conséquence écrite, doublons sans casse ni accents.</summary>
[Collection("État applicatif statique séquentiel")]
public class ReferentielStatutsViewModelTests : IDisposable
{
    public ReferentielStatutsViewModelTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static async Task<(StatutsElevesViewModel Vm, FauxStatutsEleves Statuts)> CreerElevesAsync(Action<FauxStatutsEleves>? preparer = null)
    {
        var statuts = new FauxStatutsEleves();
        preparer?.Invoke(statuts);
        var vm = new StatutsElevesViewModel(statuts);
        await vm.ChargerAsync();
        return (vm, statuts);
    }

    private static async Task<(StatutsEnseignantsViewModel Vm, FauxStatutsEnseignants Statuts)> CreerEnseignantsAsync(Action<FauxStatutsEnseignants>? preparer = null)
    {
        var statuts = new FauxStatutsEnseignants();
        preparer?.Invoke(statuts);
        var vm = new StatutsEnseignantsViewModel(statuts);
        await vm.ChargerAsync();
        return (vm, statuts);
    }

    // ---------- Élèves ----------

    [Fact]
    public async Task Un_statut_d_eleve_derive_son_code_du_libelle_et_dit_la_consequence_de_son_choix()
    {
        var (vm, statuts) = await CreerElevesAsync();

        vm.NouveauLibelle = "Transféré à l'étranger";
        await vm.AjouterCommand.ExecuteAsync(null);

        var statut = Assert.Single(statuts.Statuts);
        Assert.Equal("TRANSFERE_A_L_ETRANGER", statut.Code);
        Assert.Equal("Transféré à l'étranger", statut.Libelle);
        Assert.False(statut.CompteCommeActif);
        Assert.Equal("Le statut « Transféré à l'étranger » est ajouté. Les élèves qui l'auront ne seront plus comptés dans les effectifs.", vm.MessageSucces);
        Assert.Single(vm.Statuts);
        Assert.Equal(string.Empty, vm.NouveauLibelle);
    }

    [Fact]
    public async Task Choisir_dans_les_effectifs_est_transmis_et_annonce_dans_le_message()
    {
        var (vm, statuts) = await CreerElevesAsync();

        vm.DefinirDansEffectifsCommand.Execute(null);
        Assert.Equal("Les élèves de ce statut sont comptés dans les effectifs et restent dans les listes d'appel.", vm.ConsequenceEffectifs);
        vm.NouveauLibelle = "Redoublant";
        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.True(statuts.Statuts.Single().CompteCommeActif);
        Assert.Equal("Le statut « Redoublant » est ajouté. Les élèves qui l'auront resteront comptés dans les effectifs.", vm.MessageSucces);
        Assert.False(vm.CompteDansLesEffectifs); // le formulaire revient à son état initial
    }

    [Fact]
    public async Task Choisir_hors_effectifs_remet_la_consequence_correspondante()
    {
        var (vm, _) = await CreerElevesAsync();

        vm.DefinirDansEffectifsCommand.Execute(null);
        vm.DefinirHorsEffectifsCommand.Execute(null);

        Assert.False(vm.CompteDansLesEffectifs);
        Assert.StartsWith("Les élèves de ce statut ne sont plus comptés", vm.ConsequenceEffectifs);
    }

    [Fact]
    public async Task Un_libelle_vide_donne_un_message_avec_l_exemple_des_eleves()
    {
        var (vm, statuts) = await CreerElevesAsync();

        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.Equal("Le libellé est obligatoire (ex. « Transféré »).", vm.NouveauLibelleErreur);
        Assert.Equal("Corrigez le champ signalé en rouge avant d'ajouter le statut.", vm.MessageErreur);
        Assert.Empty(statuts.Statuts);
    }

    [Fact]
    public async Task Un_doublon_est_refuse_sans_tenir_compte_de_la_casse_ni_des_accents()
    {
        var (vm, statuts) = await CreerElevesAsync();
        vm.NouveauLibelle = "Abandon";
        await vm.AjouterCommand.ExecuteAsync(null);

        vm.NouveauLibelle = "ABANDON";
        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.Equal("Un statut équivalent existe déjà.", vm.NouveauLibelleErreur);
        Assert.Single(statuts.Statuts);
    }

    [Fact]
    public async Task Un_statut_systeme_existant_compte_pour_le_controle_de_doublon()
    {
        var (vm, _) = await CreerElevesAsync(s => s.Statuts.Add(new StatutEleveApiDto(Guid.NewGuid(), "INSCRIT", "Inscrit", Systeme: true, CompteCommeActif: true)));

        vm.NouveauLibelle = "inscrit";

        Assert.Equal("Un statut équivalent existe déjà.", vm.NouveauLibelleErreur);
        Assert.True(vm.Statuts[0].EstSysteme);
        Assert.Equal("Dans les effectifs", vm.Statuts[0].EtatEffectifsTexte);
    }

    [Fact]
    public async Task Un_echec_technique_donne_le_message_de_l_option()
    {
        var (vm, _) = await CreerElevesAsync(s => s.EchecEcriture = new InvalidOperationException("FOREIGN KEY constraint failed"));

        vm.NouveauLibelle = "Exclu";
        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.Equal("Le statut n'a pas pu être enregistré sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.", vm.MessageErreur);
        Assert.DoesNotContain("FOREIGN", vm.MessageErreur);
        Assert.Equal("Exclu", vm.NouveauLibelle);
    }

    [Fact]
    public async Task Un_echec_de_chargement_verrouille_l_ajout_et_Reessayer_le_rouvre()
    {
        var (vm, statuts) = await CreerElevesAsync(s => s.EchecLecture = new InvalidOperationException("boom"));

        Assert.True(vm.ChargementEchoue);
        Assert.Equal("Les statuts des élèves n'ont pas pu être chargés sur ce poste.", vm.ErreurChargement);
        Assert.False(vm.PeutAjouter);

        statuts.EchecLecture = null;
        await vm.ReessayerChargementCommand.ExecuteAsync(null);

        Assert.True(vm.PeutAjouter);
    }

    [Fact]
    public async Task Sans_permission_l_ajout_est_impossible()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Enseignant", ["note.consulter"]);
        var (vm, statuts) = await CreerElevesAsync();

        Assert.True(vm.EstEnLectureSeule);

        vm.NouveauLibelle = "Exclu";
        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.Empty(statuts.Statuts);
    }

    // ---------- Enseignants ----------

    [Fact]
    public async Task Un_statut_d_enseignant_n_a_pas_de_choix_d_effectifs_et_derive_son_code()
    {
        var (vm, statuts) = await CreerEnseignantsAsync();

        Assert.False(vm.AvecEffectifs);

        vm.NouveauLibelle = "Vacataire";
        await vm.AjouterCommand.ExecuteAsync(null);

        var statut = Assert.Single(statuts.Statuts);
        Assert.Equal("VACATAIRE", statut.Code);
        Assert.Equal("Le statut « Vacataire » est ajouté.", vm.MessageSucces);
        Assert.False(vm.Statuts[0].AUnEtatEffectifs);
    }

    [Fact]
    public async Task Le_message_d_un_libelle_vide_cite_l_exemple_des_enseignants()
    {
        var (vm, _) = await CreerEnseignantsAsync();

        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.Equal("Le libellé est obligatoire (ex. « Vacataire »).", vm.NouveauLibelleErreur);
    }

    [Fact]
    public async Task Un_doublon_d_enseignant_est_refuse()
    {
        var (vm, statuts) = await CreerEnseignantsAsync();
        vm.NouveauLibelle = "Permanent";
        await vm.AjouterCommand.ExecuteAsync(null);

        vm.NouveauLibelle = "permanent";
        await vm.AjouterCommand.ExecuteAsync(null);

        Assert.Equal("Un statut équivalent existe déjà.", vm.NouveauLibelleErreur);
        Assert.Single(statuts.Statuts);
    }

    [Fact]
    public async Task Le_titre_et_la_description_different_selon_la_section()
    {
        var (eleves, _) = await CreerElevesAsync();
        var (enseignants, _) = await CreerEnseignantsAsync();

        Assert.Equal("Statuts des élèves", eleves.Titre);
        Assert.Equal("Statuts des enseignants", enseignants.Titre);
        Assert.Contains("Nouvel élève", eleves.Description);
        Assert.Contains("Nouvel enseignant", enseignants.Description);
    }
}
