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
        Assert.True(vm.BlocageBulletinImpaye);
        Assert.False(vm.AChangementsNonEnregistres);
        Assert.False(vm.EnregistrerReglesCommand.CanExecute(null));
        Assert.False(vm.AnnulerModificationsCommand.CanExecute(null));
    }

    [Fact]
    public async Task Une_modification_active_Enregistrer_et_Annuler_la_defait()
    {
        var (vm, _) = await CreerAsync();

        vm.DelaiJustificationAbsenceJours = 8m;

        Assert.True(vm.AChangementsNonEnregistres);
        Assert.True(vm.EnregistrerReglesCommand.CanExecute(null));
        Assert.True(vm.AfficherTexteModificationsEnAttente);

        vm.AnnulerModificationsCommand.Execute(null);

        Assert.Equal(7m, vm.DelaiJustificationAbsenceJours);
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
    }

    [Fact]
    public async Task Un_champ_efface_donne_un_message_qui_dit_quoi_saisir_au_lieu_d_un_zero_silencieux()
    {
        var (vm, etab) = await CreerAsync();

        vm.DelaiJustificationAbsenceJours = null;

        Assert.Equal("Indiquez le délai en jours (un nombre entier entre 0 et 365).", vm.DelaiErreur);

        await vm.EnregistrerReglesCommand.ExecuteAsync(null);

        Assert.Equal("Corrigez les champs signalés en rouge avant d'enregistrer.", vm.MessageErreur);
        Assert.Empty(etab.ModificationsAcademiques);
    }

    [Fact]
    public async Task Enregistrer_transmet_les_valeurs_et_garde_le_mode_de_matricule_et_la_capacite_enregistres()
    {
        var (vm, etab) = await CreerAsync();

        vm.SeuilMoyennePassage = 9.75m;
        vm.DelaiJustificationAbsenceJours = 8m;
        await vm.EnregistrerReglesCommand.ExecuteAsync(null);

        var envoyee = Assert.Single(etab.ModificationsAcademiques);
        Assert.Equal(9.75m, envoyee.SeuilMoyennePassage);
        Assert.Equal(8, envoyee.DelaiJustificationAbsenceJours);
        Assert.Equal(45, envoyee.CapaciteMaxClasse); // plus modifiable d'ici : renvoyée telle quelle
        Assert.True(envoyee.BlocageBulletinSiImpaye);
        Assert.False(envoyee.GenerationMatriculeAutomatique); // jamais modifié depuis cet écran
        Assert.Equal("Les règles académiques sont enregistrées : seuil de passage 9,75/20, délai de justification 8 jours. Elles seront synchronisées avec le serveur automatiquement.", vm.MessageSucces);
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
        vm.DelaiJustificationAbsenceJours = 9m;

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

        vm.DelaiJustificationAbsenceJours = 10m;
        Assert.False(vm.EnregistrerReglesCommand.CanExecute(null));
        Assert.Empty(etab.ModificationsAcademiques);

        etab.EchecLecture = null;
        await vm.ReessayerChargementCommand.ExecuteAsync(null);

        Assert.False(vm.ChargementEchoue);
        Assert.True(vm.EstFormulaireModifiable);
        Assert.Equal(7m, vm.DelaiJustificationAbsenceJours);
    }

    [Fact]
    public async Task Un_echec_technique_d_ecriture_donne_le_message_de_l_option_et_conserve_la_saisie()
    {
        var (vm, _) = await CreerAsync(e => e.EchecEcritureAcademique = new InvalidOperationException("SQLITE_IOERR"));

        vm.DelaiJustificationAbsenceJours = 12m;
        await vm.EnregistrerReglesCommand.ExecuteAsync(null);

        Assert.Equal("Les réglages n'ont pas pu être enregistrés sur ce poste. Vos modifications sont conservées à l'écran : vous pouvez réessayer.", vm.MessageErreur);
        Assert.DoesNotContain("SQLITE", vm.MessageErreur);
        Assert.Equal(12m, vm.DelaiJustificationAbsenceJours);
        Assert.True(vm.AChangementsNonEnregistres);
    }

    [Fact]
    public async Task Un_refus_metier_est_cite_dans_le_message_d_echec()
    {
        var (vm, _) = await CreerAsync(e => e.EchecEcritureAcademique = new DomainException("Vous n'avez pas le droit de modifier les réglages académiques."));

        vm.DelaiJustificationAbsenceJours = 12m;
        await vm.EnregistrerReglesCommand.ExecuteAsync(null);

        Assert.StartsWith("Les règles n'ont pas pu être enregistrées : Vous n'avez pas le droit de modifier les réglages académiques.", vm.MessageErreur);
    }

    [Fact]
    public async Task Une_nouvelle_saisie_efface_le_message_de_succes_precedent()
    {
        var (vm, _) = await CreerAsync();
        vm.DelaiJustificationAbsenceJours = 8m;
        await vm.EnregistrerReglesCommand.ExecuteAsync(null);
        Assert.NotNull(vm.MessageSucces);

        vm.DelaiJustificationAbsenceJours = 9m;

        Assert.Null(vm.MessageSucces);
    }

    [Fact]
    public async Task Sans_le_droit_de_modifier_l_etablissement_le_formulaire_est_en_lecture_seule()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Secrétaire", ["eleve.consulter"]);
        var (vm, etab) = await CreerAsync();

        Assert.True(vm.EstEnLectureSeule);
        Assert.False(vm.EstFormulaireModifiable);

        vm.DelaiJustificationAbsenceJours = 12m;
        Assert.False(vm.EnregistrerReglesCommand.CanExecute(null));
        Assert.Empty(etab.ModificationsAcademiques);
    }

    [Fact]
    public async Task Chaque_reglage_dit_honnetement_s_il_est_applique()
    {
        var (vm, _) = await CreerAsync();

        Assert.Equal("Utilisé par le conseil de classe pour proposer la décision de passage.", vm.AppliqueTexteSeuil);
        Assert.Equal("Appliqué à l'export et à l'impression des bulletins : un élève qui a une échéance échue non réglée en est retiré, avec le montant dû.", vm.AppliqueTexteBlocage);
        Assert.DoesNotContain("Pas encore appliqué", vm.AppliqueTexteDelai);
    }

    // ---------- Note de conduite par défaut (spec 2026-11-06) ----------

    [Fact]
    public async Task La_note_de_conduite_par_defaut_se_charge_s_enregistre_et_s_efface()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Direction", [CodesPermission.EtablissementModifier]);
        var (vm, etab) = await CreerAsync(e => e.Etablissement = e.Etablissement with { NoteConduiteParDefaut = null });
        Assert.Null(vm.NoteConduiteParDefaut);

        vm.NoteConduiteParDefaut = 18m;
        await vm.EnregistrerReglesCommand.ExecuteAsync(null);

        Assert.Equal(18m, etab.DerniereModificationAcademique!.NoteConduiteParDefaut);
        Assert.Contains("note de conduite par défaut 18/20", vm.MessageSucces);

        vm.NoteConduiteParDefaut = null;
        await vm.EnregistrerReglesCommand.ExecuteAsync(null);

        Assert.Null(etab.DerniereModificationAcademique!.NoteConduiteParDefaut);
        Assert.Contains("note de conduite par défaut retirée", vm.MessageSucces);
    }

    [Fact]
    public async Task Une_note_de_conduite_hors_bornes_est_signalee_et_rien_n_est_enregistre()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Direction", [CodesPermission.EtablissementModifier]);
        var (vm, etab) = await CreerAsync();

        vm.NoteConduiteParDefaut = 25m;

        Assert.Equal("La note de conduite par défaut doit être comprise entre 0 et 20.", vm.NoteConduiteErreur);
        await vm.EnregistrerReglesCommand.ExecuteAsync(null);
        Assert.Empty(etab.ModificationsAcademiques);
    }

    [Fact]
    public async Task Le_coefficient_de_la_conduite_vaut_1_par_defaut_et_s_enregistre()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Direction", [CodesPermission.EtablissementModifier]);
        var (vm, etab) = await CreerAsync(e => e.Etablissement = e.Etablissement with { NoteConduiteParDefaut = 18m, CoefficientConduite = null });
        Assert.Equal(1m, vm.CoefficientConduite);
        Assert.False(vm.AChangementsNonEnregistres);

        vm.CoefficientConduite = 2m;
        await vm.EnregistrerReglesCommand.ExecuteAsync(null);

        Assert.Equal(2m, etab.DerniereModificationAcademique!.CoefficientConduite);
        Assert.Contains("coefficient de la conduite 2", vm.MessageSucces);
    }

    [Fact]
    public async Task Un_coefficient_de_conduite_nul_est_signale_et_rien_n_est_enregistre()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Direction", [CodesPermission.EtablissementModifier]);
        var (vm, etab) = await CreerAsync();

        vm.CoefficientConduite = 0m;

        Assert.Equal("Le coefficient de la conduite doit être supérieur à 0 et ne peut pas dépasser 20.", vm.CoefficientConduiteErreur);
        await vm.EnregistrerReglesCommand.ExecuteAsync(null);
        Assert.Empty(etab.ModificationsAcademiques);
    }

    private sealed class FakeOrganisation(bool? valeur) : IServiceOrganisationEdt
    {
        public bool? Valeur { get; private set; } = valeur;
        public Task<bool?> ObtenirAsync(System.Threading.CancellationToken ct) => Task.FromResult(Valeur);
        public Task DefinirAsync(bool hebdomadaire, System.Threading.CancellationToken ct) { Valeur = hebdomadaire; return Task.CompletedTask; }
    }

    [Fact]
    public async Task Organisation_de_l_emploi_du_temps_dit_la_consequence_puis_s_enregistre()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Direction", [CodesPermission.EtablissementModifier]);
        var service = new FakeOrganisation(null);
        var vm = new OrganisationEmploiDuTempsViewModel(service);
        await vm.ChargerAsync();

        Assert.Contains("Pas encore choisi", vm.EtatActuel);
        Assert.False(vm.EnregistrerCommand.CanExecute(null));

        vm.SemaineChoisie = true;
        Assert.True(vm.AChangement);
        Assert.Contains("Aucun cours n'est supprimé", vm.Consequence);
        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.True(service.Valeur);
        Assert.False(vm.AChangement);
        Assert.Equal("Actuellement : différent chaque semaine.", vm.EtatActuel);
        Assert.NotNull(vm.MessageSucces);
    }

    [Fact]
    public async Task Organisation_de_l_emploi_du_temps_est_en_lecture_seule_sans_le_droit()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Secrétaire", ["eleve.consulter"]);
        var vm = new OrganisationEmploiDuTempsViewModel(new FakeOrganisation(false));
        await vm.ChargerAsync();
        vm.SemaineChoisie = true;
        Assert.False(vm.EstModifiable);
        Assert.False(vm.EnregistrerCommand.CanExecute(null));
    }
}
