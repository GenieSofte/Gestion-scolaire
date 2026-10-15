using System;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Section « Règles » de Paramètres &gt; Académique (RAPPORT.md §96, Phase 1) : suivi des modifications, validation champ par
/// champ avec les bornes du Domaine, verrouillage si le chargement échoue (plus d'écrasement par des valeurs par défaut), messages de
/// résultat propres à chaque réglage modifié, droits.</summary>
[Collection("État applicatif statique séquentiel")]
public class ReglesAcademiquesViewModelTests : IDisposable
{
    public ReglesAcademiquesViewModelTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static async Task<(ReglesAcademiquesViewModel Vm, FauxEtablissement Etab)> CreerAsync(Action<FauxEtablissement>? preparer = null)
    {
        var etab = new FauxEtablissement();
        etab.Etablissement = etab.Etablissement with
        {
            SeuilMoyennePassage = 12m, DelaiJustificationAbsenceJours = 7, CapaciteMaxClasse = 45, BlocageBulletinSiImpaye = true,
            GenerationMatriculeAutomatique = false,
        };
        preparer?.Invoke(etab);
        var vm = new ReglesAcademiquesViewModel(etab);
        await vm.ChargerAsync();
        return (vm, etab);
    }

    [Fact]
    public async Task Le_chargement_affiche_les_valeurs_enregistrees_sans_modification_en_attente()
    {
        var (vm, _) = await CreerAsync();

        Assert.Equal(12m, vm.SeuilMoyennePassage);
        Assert.Equal(7m, vm.DelaiJustificationAbsenceJours);
        Assert.Equal(45m, vm.CapaciteMaxClasse);
        Assert.True(vm.BlocageBulletinImpaye);
        Assert.False(vm.AChangementsNonEnregistres);
        Assert.False(vm.EnregistrerReglesCommand.CanExecute(null));
        Assert.False(vm.AnnulerModificationsCommand.CanExecute(null));
    }

    [Fact]
    public async Task Une_modification_active_Enregistrer_et_Annuler_la_defait()
    {
        var (vm, _) = await CreerAsync();

        vm.CapaciteMaxClasse = 50m;

        Assert.True(vm.AChangementsNonEnregistres);
        Assert.True(vm.EnregistrerReglesCommand.CanExecute(null));
        Assert.True(vm.AfficherTexteModificationsEnAttente);

        vm.AnnulerModificationsCommand.Execute(null);

        Assert.Equal(45m, vm.CapaciteMaxClasse);
        Assert.False(vm.AChangementsNonEnregistres);
    }

    [Theory]
    [InlineData(25, "Le seuil doit être compris entre 0 et 20.")]
    [InlineData(-1, "Le seuil doit être compris entre 0 et 20.")]
    [InlineData(9.9, "Le seuil doit être un multiple de 0,25 (par exemple 9,75 ou 10).")]
    public async Task Un_seuil_hors_bornes_ou_hors_pas_est_signale_sous_son_champ(double saisie, string message)
    {
        var (vm, _) = await CreerAsync();

        vm.SeuilMoyennePassage = (decimal)saisie;

        Assert.Equal(message, vm.SeuilErreur);
        Assert.Null(vm.DelaiErreur);
        Assert.Null(vm.CapaciteErreur);
    }

    [Fact]
    public async Task Un_champ_efface_donne_un_message_qui_dit_quoi_saisir_au_lieu_d_un_zero_silencieux()
    {
        var (vm, etab) = await CreerAsync();

        vm.DelaiJustificationAbsenceJours = null;
        vm.CapaciteMaxClasse = null;

        Assert.Equal("Indiquez le délai en jours (un nombre entier entre 0 et 365).", vm.DelaiErreur);
        Assert.Equal("Indiquez la capacité maximale d'une classe (un nombre entier entre 1 et 500).", vm.CapaciteErreur);

        await vm.EnregistrerReglesCommand.ExecuteAsync(null);

        Assert.Equal("Corrigez les champs signalés en rouge avant d'enregistrer.", vm.MessageErreur);
        Assert.Empty(etab.ModificationsAcademiques);
    }

    [Fact]
    public async Task Enregistrer_transmet_les_valeurs_et_garde_le_mode_de_matricule_enregistre()
    {
        var (vm, etab) = await CreerAsync();

        vm.SeuilMoyennePassage = 9.75m;
        vm.CapaciteMaxClasse = 50m;
        await vm.EnregistrerReglesCommand.ExecuteAsync(null);

        var envoyee = Assert.Single(etab.ModificationsAcademiques);
        Assert.Equal(9.75m, envoyee.SeuilMoyennePassage);
        Assert.Equal(7, envoyee.DelaiJustificationAbsenceJours);
        Assert.Equal(50, envoyee.CapaciteMaxClasse);
        Assert.True(envoyee.BlocageBulletinSiImpaye);
        Assert.False(envoyee.GenerationMatriculeAutomatique); // jamais modifié depuis cet écran
        Assert.Equal("Les règles académiques sont enregistrées : seuil de passage 9,75/20, capacité maximale 50 élèves. Elles seront synchronisées avec le serveur automatiquement.", vm.MessageSucces);
        Assert.False(vm.AChangementsNonEnregistres);
    }

    [Fact]
    public async Task Le_message_de_succes_nomme_le_blocage_du_bulletin_quand_il_change()
    {
        var (vm, _) = await CreerAsync();

        vm.BlocageBulletinImpaye = false;
        await vm.EnregistrerReglesCommand.ExecuteAsync(null);

        Assert.Contains("blocage du bulletin en cas d'impayé désactivé", vm.MessageSucces);
    }

    [Fact]
    public async Task Le_mode_de_matricule_relu_juste_avant_l_ecriture_n_est_jamais_contredit()
    {
        var (vm, etab) = await CreerAsync();
        vm.CapaciteMaxClasse = 55m;

        // Quelqu'un a changé le mode entre le chargement de l'écran et l'enregistrement.
        etab.Etablissement = etab.Etablissement with { GenerationMatriculeAutomatique = true };
        await vm.EnregistrerReglesCommand.ExecuteAsync(null);

        Assert.True(etab.DerniereModificationAcademique!.GenerationMatriculeAutomatique);
    }

    [Fact]
    public async Task Un_echec_de_chargement_verrouille_le_formulaire_et_empeche_d_ecraser_les_vraies_valeurs()
    {
        var (vm, etab) = await CreerAsync(e => e.EchecLecture = new InvalidOperationException("no such column"));

        Assert.True(vm.ChargementEchoue);
        Assert.Equal("Les règles académiques de l'établissement n'ont pas pu être chargées sur ce poste.", vm.ErreurChargement);
        Assert.False(vm.EstFormulaireModifiable);

        vm.CapaciteMaxClasse = 70m;
        Assert.False(vm.EnregistrerReglesCommand.CanExecute(null));
        Assert.Empty(etab.ModificationsAcademiques);

        etab.EchecLecture = null;
        await vm.ReessayerChargementCommand.ExecuteAsync(null);

        Assert.False(vm.ChargementEchoue);
        Assert.True(vm.EstFormulaireModifiable);
        Assert.Equal(45m, vm.CapaciteMaxClasse);
    }

    [Fact]
    public async Task Un_echec_technique_d_ecriture_donne_le_message_de_l_option_et_conserve_la_saisie()
    {
        var (vm, _) = await CreerAsync(e => e.EchecEcritureAcademique = new InvalidOperationException("SQLITE_IOERR"));

        vm.CapaciteMaxClasse = 80m;
        await vm.EnregistrerReglesCommand.ExecuteAsync(null);

        Assert.Equal("Les réglages n'ont pas pu être enregistrés sur ce poste. Vos modifications sont conservées à l'écran : vous pouvez réessayer.", vm.MessageErreur);
        Assert.DoesNotContain("SQLITE", vm.MessageErreur);
        Assert.Equal(80m, vm.CapaciteMaxClasse);
        Assert.True(vm.AChangementsNonEnregistres);
    }

    [Fact]
    public async Task Un_refus_metier_est_cite_dans_le_message_d_echec()
    {
        var (vm, _) = await CreerAsync(e => e.EchecEcritureAcademique = new DomainException("Vous n'avez pas le droit de modifier les réglages académiques."));

        vm.CapaciteMaxClasse = 80m;
        await vm.EnregistrerReglesCommand.ExecuteAsync(null);

        Assert.StartsWith("Les règles n'ont pas pu être enregistrées : Vous n'avez pas le droit de modifier les réglages académiques.", vm.MessageErreur);
    }

    [Fact]
    public async Task Une_nouvelle_saisie_efface_le_message_de_succes_precedent()
    {
        var (vm, _) = await CreerAsync();
        vm.CapaciteMaxClasse = 50m;
        await vm.EnregistrerReglesCommand.ExecuteAsync(null);
        Assert.NotNull(vm.MessageSucces);

        vm.CapaciteMaxClasse = 51m;

        Assert.Null(vm.MessageSucces);
    }

    [Fact]
    public async Task Sans_le_droit_de_modifier_l_etablissement_le_formulaire_est_en_lecture_seule()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Secrétaire", ["eleve.consulter"]);
        var (vm, etab) = await CreerAsync();

        Assert.True(vm.EstEnLectureSeule);
        Assert.False(vm.EstFormulaireModifiable);

        vm.CapaciteMaxClasse = 80m;
        Assert.False(vm.EnregistrerReglesCommand.CanExecute(null));
        Assert.Empty(etab.ModificationsAcademiques);
    }

    [Fact]
    public async Task Les_reglages_non_appliques_le_disent_honnetement()
    {
        var (vm, _) = await CreerAsync();

        Assert.Equal("Aucun traitement de l'application n'utilise encore ce seuil.", vm.AppliqueTexteSeuil);
        Assert.Equal("Aucune alerte n'est encore déclenchée quand une classe atteint ce nombre.", vm.AppliqueTexteCapacite);
        Assert.Equal("La génération du bulletin n'est pas encore bloquée en cas d'impayé.", vm.AppliqueTexteBlocage);
        Assert.DoesNotContain("Pas encore appliqué", vm.AppliqueTexteDelai);
    }
}
