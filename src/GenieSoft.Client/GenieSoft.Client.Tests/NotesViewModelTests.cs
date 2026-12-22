using System;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.ViewModels.Notes;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

internal static class ModalesDeTest
{
    /// <summary>Attend (brièvement) qu'une modale du type voulu soit ouverte : les commandes asynchrones de l'écran s'arrêtent à <c>OuvrirAsync</c> tant qu'on ne l'a pas fermée.</summary>
    public static async Task<T> AttendreAsync<T>() where T : class
    {
        for (var i = 0; i < 200; i++)
        {
            if (ServiceModal.Instance.ModalActif is T modale)
            {
                return modale;
            }

            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        throw new Xunit.Sdk.XunitException($"Aucune modale {typeof(T).Name} n'a été ouverte (modale active : {ServiceModal.Instance.ModalActif?.GetType().Name ?? "aucune"}).");
    }
}

/// <summary>L'écran « Notes &amp; bulletins › Saisie des notes » (RAPPORT.md §109 audit, §110 implémentation) : contexte fiable, saisie par évaluation, validation à la frappe, enregistrement des seules cellules
/// modifiées, messages de succès et d'échec, droits. Le ViewModel est lu comme l'écran le lit ; les services sont des faux avec état (voir <see cref="BancNotes"/>).</summary>
[Collection("État applicatif statique séquentiel")]
public class NotesViewModelTests : IDisposable
{
    public NotesViewModelTests() => Nettoyer();

    public void Dispose() => Nettoyer();

    private static void Nettoyer()
    {
        ServiceModal.Instance.ModalActif = null;
        SessionUtilisateur.Fermer();
        ContexteSaisieNotes.Reinitialiser();
    }

    // =====================================================================================================
    // Contexte : classe, matière, période
    // =====================================================================================================

    [Fact]
    public async Task Avant_tout_choix_la_periode_en_cours_est_preselectionnee_et_seules_les_periodes_de_l_annee_en_cours_sont_proposees()
    {
        var banc = await BancNotes.CreerAsync(choisirClasse: false);

        Assert.Equal(["Trimestre 1", "Trimestre 2"], banc.Vm.PeriodesDisponibles.Select(p => p.Nom));
        Assert.Equal("Trimestre 1", banc.Vm.PeriodeSelectionnee!.Nom);
        Assert.False(banc.Vm.ContexteComplet);
        Assert.Empty(banc.Vm.Evaluations);
    }

    [Fact]
    public async Task Les_classes_de_l_annee_en_cours_viennent_d_abord_et_les_autres_portent_leur_annee()
    {
        var banc = await BancNotes.CreerAsync(choisirClasse: false);

        Assert.Equal(["6ème A", "5ème B · 2025-2026"], banc.Vm.ClassesDisponibles.Select(c => c.Libelle));
    }

    /// <summary>Bug du 2026-12-22 (Travail 24c) : après « Préparer 2027-2028 », la copie de la 6ème A apparaissait dans la liste ; entre deux
    /// trimestres (aucune période en cours), toutes les années se mêlaient sans libellé. L'année de la barre latérale sert alors de repère.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task La_classe_preparee_pour_l_annee_suivante_n_apparait_pas(bool entreDeuxTrimestres)
    {
        var banc = await BancNotes.CreerAsync(choisirClasse: false, preparer: b =>
        {
            b.AvecAnneePreparee = true;
            b.SansPeriodeEnCours = entreDeuxTrimestres;
            AnneeActive.Definir([new AnneeScolaireApiDto(b.IdAnnee, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 15))], new DateTime(2026, 12, 22));
        });

        Assert.Equal(["6ème A", "5ème B · 2025-2026"], banc.Vm.ClassesDisponibles.Select(c => c.Libelle));
    }

    [Fact]
    public async Task Choisir_une_classe_propose_ses_matieres_reelles_presele_la_seule_matiere_et_charge_les_evaluations()
    {
        var banc = await BancNotes.CreerAsync();

        Assert.Equal(["Mathématiques"], banc.Vm.MatieresDisponibles.Select(m => m.Nom)); // Français n'est pas affectée à cette classe
        Assert.Equal("Mathématiques", banc.Vm.MatiereSelectionnee!.Nom);
        Assert.True(banc.Vm.ContexteComplet);
        Assert.Equal("6ème A · Mathématiques", banc.Vm.TitreContexte);
        Assert.Equal("Halima Issoufou · 3 élèves", banc.Vm.DetailContexte);
        Assert.Equal(["Devoir 1", "Interrogation"], banc.Vm.Evaluations.Select(e => e.Nom));
    }

    [Fact]
    public async Task Choisir_une_classe_d_une_autre_annee_remplace_les_periodes_par_celles_de_cette_annee()
    {
        var banc = await BancNotes.CreerAsync();

        banc.Vm.ClasseSelectionnee = banc.Vm.ClassesDisponibles.First(c => c.Id == banc.IdClassePassee);
        await banc.Vm.ChargementContexte;

        Assert.Equal(["Trimestre 3"], banc.Vm.PeriodesDisponibles.Select(p => p.Nom));
        Assert.Equal("Trimestre 3", banc.Vm.PeriodeSelectionnee!.Nom);
        Assert.Empty(banc.Vm.Evaluations);
        Assert.True(banc.Vm.AucuneEvaluation);
    }

    [Fact]
    public async Task Le_dernier_contexte_est_rappele_a_la_navigation_suivante_pour_le_meme_utilisateur()
    {
        var banc = await BancNotes.CreerAsync();
        await banc.Vm.SelectionnerEvaluationCommand.ExecuteAsync(banc.Vm.Evaluations.First(e => e.Id == banc.IdDevoir));

        await banc.ConstruireAsync();

        Assert.Equal(banc.IdClasse, banc.Vm.ClasseSelectionnee!.Id);
        Assert.Equal(banc.IdMatiere, banc.Vm.MatiereSelectionnee!.Id);
        Assert.Equal(banc.IdPeriode, banc.Vm.PeriodeSelectionnee!.Id);
        Assert.Equal(banc.IdDevoir, banc.Vm.EvaluationSelectionnee!.Id);
    }

    [Fact]
    public async Task Le_dernier_contexte_n_est_pas_rappele_a_un_autre_utilisateur()
    {
        var banc = await BancNotes.CreerAsync();
        SessionUtilisateur.Fermer();
        SessionUtilisateur.Ouvrir("autre-jeton", Guid.NewGuid(), "Autre", BancNotes.Tous);

        await banc.ConstruireAsync();

        Assert.Null(banc.Vm.ClasseSelectionnee);
        Assert.False(banc.Vm.ContexteComplet);
    }

    [Fact]
    public async Task L_evaluation_proposee_par_defaut_est_la_derniere_encore_ouverte()
    {
        var banc = await BancNotes.CreerAsync();

        Assert.Equal("Interrogation", banc.Vm.EvaluationSelectionnee!.Nom);
        Assert.True(banc.Vm.Evaluations.Single(e => e.Id == banc.IdInterro).EstSelectionnee);
        Assert.False(banc.Vm.Evaluations.Single(e => e.Id == banc.IdDevoir).EstSelectionnee);
    }

    [Fact]
    public async Task Des_referentiels_illisibles_donnent_un_message_clair_sans_texte_technique_et_Reessayer_les_relit()
    {
        var banc = await BancNotes.CreerAsync(choisirClasse: false, preparer: b => b.Referentiels.Panne = new InvalidOperationException("SQLite Error 5: 'database is locked'"));

        Assert.Equal("Les classes, matières et périodes n'ont pas pu être chargées.", banc.Vm.ErreurReferentiels);
        Assert.DoesNotContain("SQLite", banc.Vm.ErreurReferentiels);
        Assert.False(banc.Vm.EstChargementReferentiels);

        banc.Referentiels.Panne = null;
        await banc.Vm.ReessayerReferentielsCommand.ExecuteAsync(null);

        Assert.Null(banc.Vm.ErreurReferentiels);
        Assert.Equal(2, banc.Vm.ClassesDisponibles.Count);
    }

    [Fact]
    public async Task Une_lecture_des_notes_impossible_a_son_propre_message_et_Reessayer_recharge()
    {
        var banc = await BancNotes.CreerAsync(choisirClasse: false);
        banc.Notes.PanneLecture = new InvalidOperationException("SQLite Error 5: 'database is locked'");

        banc.Vm.ClasseSelectionnee = banc.Vm.ClassesDisponibles.First(c => c.Id == banc.IdClasse);
        await banc.Vm.ChargementContexte;

        Assert.Equal("Les notes de 6ème A · Mathématiques n'ont pas pu être chargées. Vos autres données ne sont pas touchées.", banc.Vm.ErreurGrille);
        Assert.DoesNotContain("SQLite", banc.Vm.ErreurGrille);
        Assert.Empty(banc.Vm.Evaluations);
        Assert.False(banc.Vm.EstChargementGrille);

        banc.Notes.PanneLecture = null;
        await banc.Vm.ReessayerContexteCommand.ExecuteAsync(null);

        Assert.Null(banc.Vm.ErreurGrille);
        Assert.Equal(2, banc.Vm.Evaluations.Count);
    }

    [Fact]
    public async Task Un_chargement_plus_lent_qui_arrive_apres_un_changement_de_classe_est_ignore()
    {
        var banc = await BancNotes.CreerAsync(choisirClasse: false);
        var barriere = new TaskCompletionSource();
        banc.Notes.Barriere = barriere;

        banc.Vm.ClasseSelectionnee = banc.Vm.ClassesDisponibles.First(c => c.Id == banc.IdClasse);
        var premier = banc.Vm.ChargementContexte; // bloqué sur la lecture des notes
        banc.Vm.ClasseSelectionnee = banc.Vm.ClassesDisponibles.First(c => c.Id == banc.IdClassePassee);
        await banc.Vm.ChargementContexte;

        barriere.SetResult();
        await premier;

        Assert.Equal("5ème B · 2025-2026 · Mathématiques", banc.Vm.TitreContexte);
        Assert.Empty(banc.Vm.Evaluations);
        Assert.Empty(banc.Vm.Lignes);
        Assert.Equal(banc.IdClassePassee, banc.Vm.ClasseSelectionnee!.Id);
    }

    // =====================================================================================================
    // Saisie : lignes, validation à la frappe, statuts
    // =====================================================================================================

    [Fact]
    public async Task La_saisie_montre_une_ligne_par_eleve_avec_les_notes_deja_enregistrees_et_la_progression()
    {
        var banc = await BancNotes.CreerAsync();

        Assert.Equal(3, banc.Vm.Lignes.Count);
        Assert.Equal("7", banc.Ligne(banc.Aminata).Texte);
        Assert.True(banc.Ligne(banc.Aminata).EstNote);
        Assert.True(banc.Ligne(banc.Zeinabou).EstNonNote);
        Assert.Equal("1/3 saisies · 2 manquantes", banc.Vm.ProgressionTexte);
        Assert.Equal("Interrogation · 10/10/2026 · sur 10 · poids 1", banc.Vm.EnteteEvaluation);
        Assert.False(banc.Vm.ADesModifications);
        Assert.Equal(string.Empty, banc.Vm.StatutBarre);
    }

    [Fact]
    public async Task Taper_une_note_compte_la_modification_met_a_jour_la_progression_et_verrouille_le_contexte()
    {
        var banc = await BancNotes.CreerAsync();

        banc.Ligne(banc.Boubacar).Texte = "6,5";

        Assert.True(banc.Ligne(banc.Boubacar).EstModifiee);
        Assert.Equal(6.5m, banc.Ligne(banc.Boubacar).Valeur);
        Assert.Equal(1, banc.Vm.NombreModifications);
        Assert.Equal("1 modification non enregistrée", banc.Vm.StatutBarre);
        Assert.Equal("2/3 saisies · 1 manquante", banc.Vm.ProgressionTexte);
        Assert.False(banc.Vm.ContexteModifiable);
        Assert.True(banc.Vm.PeutEnregistrer);
        Assert.True(((IChangementsNonEnregistres)banc.Vm).ADesChangementsNonEnregistres);
        Assert.Equal("1 note saisie n'est pas enregistrée. Elle sera perdue si vous quittez maintenant.", ((IChangementsNonEnregistres)banc.Vm).MessageAvantDeQuitter);
    }

    [Fact]
    public async Task Une_note_hors_bareme_ou_illisible_est_signalee_sous_la_ligne_et_bloque_l_enregistrement()
    {
        var banc = await BancNotes.CreerAsync(); // « Interrogation » est notée sur 10

        banc.Ligne(banc.Boubacar).Texte = "12";
        Assert.Equal("La note doit être comprise entre 0 et 10.", banc.Ligne(banc.Boubacar).Erreur);
        Assert.True(banc.Vm.ADesErreurs);
        Assert.False(banc.Vm.PeutEnregistrer);
        Assert.Equal("Corrigez les notes signalées avant d'enregistrer.", banc.Vm.StatutBarre);

        banc.Ligne(banc.Boubacar).Texte = "abc";
        Assert.Equal("Saisissez un nombre (ex. 14,5).", banc.Ligne(banc.Boubacar).Erreur);

        banc.Ligne(banc.Boubacar).Texte = "-1";
        Assert.Equal("La note doit être comprise entre 0 et 10.", banc.Ligne(banc.Boubacar).Erreur);

        banc.Ligne(banc.Boubacar).Texte = "9";
        Assert.Null(banc.Ligne(banc.Boubacar).Erreur);
        Assert.False(banc.Vm.ADesErreurs);
        Assert.True(banc.Vm.PeutEnregistrer);
    }

    [Fact]
    public async Task Absent_efface_la_note_et_taper_une_note_retire_l_absence_les_deux_etats_sont_exclusifs()
    {
        var banc = await BancNotes.CreerAsync();
        var ligne = banc.Ligne(banc.Boubacar);

        ligne.Texte = "5";
        ligne.MarquerAbsentCommand.Execute(null);
        Assert.Equal(string.Empty, ligne.Texte);
        Assert.True(ligne.EstAbsent);
        Assert.Equal("Absent · compte 0", ligne.EtatLibelle);

        ligne.Texte = "4";
        Assert.False(ligne.EstAbsent);
        Assert.True(ligne.EstNote);
        Assert.Equal("Noté", ligne.EtatLibelle);

        ligne.MarquerNonNoteCommand.Execute(null);
        Assert.Equal(string.Empty, ligne.Texte);
        Assert.False(ligne.EstAbsent);
        Assert.True(ligne.EstNonNote);
        Assert.False(ligne.EstModifiee); // retour à l'état enregistré : rien à enregistrer
    }

    [Fact]
    public async Task Le_resume_compte_une_absence_pour_zero_et_exclut_les_non_notes()
    {
        var banc = await BancNotes.CreerAsync(); // Aminata 7/10
        banc.Ligne(banc.Boubacar).Texte = "6";
        banc.Ligne(banc.Zeinabou).MarquerAbsentCommand.Execute(null);

        Assert.Equal("3/3 saisies · 1 absent", banc.Vm.ProgressionTexte);
        Assert.Equal("4,33 / 10", banc.Vm.ResumeMoyenne); // (7 + 6 + 0) / 3
        Assert.Equal("7 / 10", banc.Vm.ResumeMeilleure);
        Assert.Equal("0 / 10", banc.Vm.ResumePlusFaible); // l'absent compte 0, comme dans la moyenne
        Assert.Equal("67 %", banc.Vm.ResumeReussite);   // 2 sur 3 (7 et 6 ≥ 5 ; l'absent, 0, échoue)
    }

    [Fact]
    public async Task La_recherche_filtre_par_nom_ou_matricule_sans_tenir_compte_des_accents_ni_de_la_casse()
    {
        var banc = await BancNotes.CreerAsync();

        banc.Vm.Recherche = "ZEINA";
        Assert.Equal(["Zeinabou Moussa"], banc.Vm.LignesAffichees.Select(l => l.Nom));

        banc.Vm.Recherche = "ne-0002";
        Assert.Equal(["Boubacar Issa"], banc.Vm.LignesAffichees.Select(l => l.Nom));

        banc.Vm.Recherche = "xyz";
        Assert.Empty(banc.Vm.LignesAffichees);
        Assert.True(banc.Vm.AucuneLigneAffichee);
        Assert.Equal("Aucun élève ne correspond à « xyz ».", banc.Vm.MessageAucuneLigne);

        banc.Vm.Recherche = string.Empty;
        Assert.Equal(3, banc.Vm.LignesAffichees.Count);
        Assert.Equal(3, banc.Vm.Lignes.Count);
    }

    // =====================================================================================================
    // Enregistrement
    // =====================================================================================================

    [Fact]
    public async Task Une_premiere_saisie_s_enregistre_sans_modale_en_n_envoyant_que_la_cellule_modifiee_avec_un_message_precis()
    {
        var banc = await BancNotes.CreerAsync();
        banc.Ligne(banc.Boubacar).Texte = "6";

        await banc.Vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Null(ServiceModal.Instance.ModalActif);
        var lot = Assert.Single(banc.Notes.Lots);
        var item = Assert.Single(lot); // les deux autres cellules, inchangées, ne sont pas envoyées
        Assert.Equal((banc.IdInterro, banc.Boubacar, 6m, false), (item.EvaluationId, item.EleveId, item.Valeur, item.Absent));
        Assert.Equal("1 note enregistrée (1 nouvelle) à 10:42.", banc.Vm.MessageConfirmation);
        Assert.Null(banc.Vm.MessageEchec);
        Assert.False(banc.Vm.ADesModifications);
        Assert.Equal("Enregistré à 10:42", banc.Vm.StatutBarre);
        Assert.True(banc.Vm.ContexteModifiable);
        Assert.Equal(6m, banc.NoteEnregistree(banc.IdInterro, banc.Boubacar)!.Valeur);
    }

    [Fact]
    public async Task Modifier_une_note_deja_enregistree_montre_avant_apres_et_l_enregistrement_attend_la_confirmation()
    {
        var banc = await BancNotes.CreerAsync(); // Aminata a déjà 7
        banc.Ligne(banc.Aminata).Texte = "8";
        banc.Ligne(banc.Boubacar).Texte = "6";

        var tache = banc.Vm.EnregistrerCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<ConfirmerModificationsNotesViewModel>();

        var changement = Assert.Single(modale.Changements); // seule la note DÉJÀ enregistrée est listée
        Assert.Equal(("Aminata Souleymane", "7", "8"), (changement.Eleve, changement.Avant, changement.Apres));
        Assert.Empty(banc.Notes.Lots); // rien n'est écrit avant la confirmation

        modale.ConfirmerCommand.Execute(null);
        await tache;

        Assert.Equal(2, Assert.Single(banc.Notes.Lots).Count);
        Assert.Equal("2 notes enregistrées (1 nouvelle, 1 modifiée) à 10:42.", banc.Vm.MessageConfirmation);
    }

    [Fact]
    public async Task Revoir_dans_la_modale_n_ecrit_rien_et_garde_les_modifications()
    {
        var banc = await BancNotes.CreerAsync();
        banc.Ligne(banc.Aminata).Texte = "8";

        var tache = banc.Vm.EnregistrerCommand.ExecuteAsync(null);
        (await ModalesDeTest.AttendreAsync<ConfirmerModificationsNotesViewModel>()).AnnulerCommand.Execute(null);
        await tache;

        Assert.Empty(banc.Notes.Lots);
        Assert.True(banc.Vm.ADesModifications);
        Assert.Null(banc.Vm.MessageConfirmation);
        Assert.Null(banc.Vm.MessageEchec);
    }

    [Fact]
    public async Task Un_echec_du_domaine_montre_son_message_garde_les_saisies_et_n_annonce_aucun_succes()
    {
        var banc = await BancNotes.CreerAsync();
        banc.Ligne(banc.Boubacar).Texte = "6";
        banc.Notes.PanneEnregistrement = new DomainException("L'évaluation « Interrogation » est verrouillée : ses notes ne peuvent plus être modifiées.");

        await banc.Vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal(
            "L'enregistrement n'a pas abouti : L'évaluation « Interrogation » est verrouillée : ses notes ne peuvent plus être modifiées. Vos saisies sont conservées à l'écran ; aucune note n'a été modifiée.",
            banc.Vm.MessageEchec);
        Assert.Null(banc.Vm.MessageConfirmation);
        Assert.True(banc.Ligne(banc.Boubacar).EstModifiee);
        Assert.True(banc.Vm.ADesModifications);
        Assert.False(banc.Vm.EstEnCoursEnregistrement);
    }

    [Fact]
    public async Task Une_panne_technique_ne_montre_jamais_son_texte_et_un_nouvel_essai_reussit()
    {
        var banc = await BancNotes.CreerAsync();
        banc.Ligne(banc.Boubacar).Texte = "6";
        banc.Notes.PanneEnregistrement = new InvalidOperationException("SQLite Error 5: 'database is locked'");

        await banc.Vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("L'enregistrement n'a pas abouti. Vos saisies sont conservées à l'écran ; aucune note n'a été modifiée. Réessayez.", banc.Vm.MessageEchec);
        Assert.DoesNotContain("SQLite", banc.Vm.MessageEchec);
        Assert.False(banc.Vm.EstEnCoursEnregistrement);
        Assert.True(banc.Vm.ADesModifications);

        banc.Notes.PanneEnregistrement = null;
        await banc.Vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Null(banc.Vm.MessageEchec);
        Assert.Equal("1 note enregistrée (1 nouvelle) à 10:42.", banc.Vm.MessageConfirmation);
        Assert.False(banc.Vm.ADesModifications);
    }

    [Fact]
    public async Task Le_message_de_succes_disparait_des_la_modification_suivante_il_ne_reste_pas_sur_un_etat_qui_a_change()
    {
        var banc = await BancNotes.CreerAsync();
        banc.Ligne(banc.Boubacar).Texte = "6";
        await banc.Vm.EnregistrerCommand.ExecuteAsync(null);
        Assert.NotNull(banc.Vm.MessageConfirmation);

        banc.Ligne(banc.Zeinabou).Texte = "3";

        Assert.Null(banc.Vm.MessageConfirmation);
        Assert.Equal("1 modification non enregistrée", banc.Vm.StatutBarre);
    }

    [Fact]
    public async Task Retirer_une_note_la_remet_a_non_note_et_l_annonce_comme_retiree()
    {
        var banc = await BancNotes.CreerAsync(); // Aminata a déjà 7
        banc.Ligne(banc.Aminata).MarquerNonNoteCommand.Execute(null);

        var tache = banc.Vm.EnregistrerCommand.ExecuteAsync(null);
        (await ModalesDeTest.AttendreAsync<ConfirmerModificationsNotesViewModel>()).ConfirmerCommand.Execute(null);
        await tache;

        var item = Assert.Single(Assert.Single(banc.Notes.Lots));
        Assert.Equal((null, false), (item.Valeur, item.Absent));
        Assert.Equal("1 note enregistrée (1 retirée) à 10:42.", banc.Vm.MessageConfirmation);
    }

    [Fact]
    public async Task Sans_modification_Enregistrer_ne_contacte_aucun_service()
    {
        var banc = await BancNotes.CreerAsync();

        await banc.Vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Empty(banc.Notes.Lots);
        Assert.Equal("Aucune modification à enregistrer.", banc.Vm.MessageConfirmation);
    }

    // =====================================================================================================
    // Droits et évaluation verrouillée
    // =====================================================================================================

    [Fact]
    public async Task Sans_le_droit_de_saisie_l_ecran_reste_consultable_mais_les_lignes_sont_en_lecture_seule()
    {
        var banc = await BancNotes.CreerAsync(BancNotes.Lecture);

        Assert.False(banc.Vm.PeutSaisir);
        Assert.True(banc.Vm.EstEnLectureSeule);
        Assert.All(banc.Vm.Lignes, l => Assert.True(l.EstLectureSeule));
        Assert.Equal("Vous pouvez consulter ces notes, mais vous n'avez pas le droit de les modifier.", banc.Vm.InfoLectureSeule);
        Assert.False(banc.Vm.PeutAjouterEvaluation);
        Assert.False(banc.Vm.BarreActionsVisible);

        banc.Ligne(banc.Boubacar).MarquerAbsentCommand.Execute(null); // sans effet sur une ligne en lecture seule
        Assert.False(banc.Ligne(banc.Boubacar).EstAbsent);

        await banc.Vm.EnregistrerCommand.ExecuteAsync(null);
        Assert.Equal("Vous n'avez pas le droit de saisir des notes. Demandez à un administrateur de le faire.", banc.Vm.MessageEchec);
        Assert.Empty(banc.Notes.Lots);
    }

    [Fact]
    public async Task Une_evaluation_verrouillee_s_affiche_en_lecture_seule_avec_son_explication()
    {
        var banc = await BancNotes.CreerAsync();

        await banc.Vm.SelectionnerEvaluationCommand.ExecuteAsync(banc.Vm.Evaluations.Single(e => e.Id == banc.IdDevoir));

        Assert.True(banc.Vm.EvaluationSelectionnee!.EstVerrouillee);
        Assert.True(banc.Vm.EstEnLectureSeule);
        Assert.All(banc.Vm.Lignes, l => Assert.True(l.EstLectureSeule));
        Assert.Equal("Cette évaluation est verrouillée : ses notes comptent dans les moyennes officielles. Pour corriger une erreur, demandez à l'administration ou à la direction de la rouvrir.", banc.Vm.InfoLectureSeule);
        Assert.Equal("10", banc.Ligne(banc.Aminata).Texte);
        Assert.Equal("16", banc.Ligne(banc.Boubacar).Texte);
        Assert.Null(banc.Vm.ModeAction);
        Assert.False(banc.Vm.AUneAction);
    }

    // =====================================================================================================
    // Changer d'évaluation avec des notes non enregistrées
    // =====================================================================================================

    [Fact]
    public async Task Changer_d_evaluation_avec_des_notes_non_enregistrees_propose_enregistrer_abandonner_ou_rester()
    {
        var banc = await BancNotes.CreerAsync();
        var devoir = banc.Vm.Evaluations.Single(e => e.Id == banc.IdDevoir);
        banc.Ligne(banc.Boubacar).Texte = "6";

        var tache = banc.Vm.SelectionnerEvaluationCommand.ExecuteAsync(devoir);
        var modale = await ModalesDeTest.AttendreAsync<ModificationsNonEnregistreesViewModel>();

        Assert.Equal("Modifications non enregistrées", modale.Titre);
        Assert.Equal("1 note de « Interrogation » n'est pas enregistrée. Que voulez-vous faire ?", modale.Message);

        modale.ResterCommand.Execute(null);
        await tache;

        Assert.Equal(banc.IdInterro, banc.Vm.EvaluationSelectionnee!.Id);
        Assert.Equal("6", banc.Ligne(banc.Boubacar).Texte);
        Assert.True(banc.Vm.ADesModifications);
    }

    [Fact]
    public async Task Abandonner_dans_la_modale_change_d_evaluation_et_perd_les_saisies_sans_rien_ecrire()
    {
        var banc = await BancNotes.CreerAsync();
        banc.Ligne(banc.Boubacar).Texte = "6";

        var tache = banc.Vm.SelectionnerEvaluationCommand.ExecuteAsync(banc.Vm.Evaluations.Single(e => e.Id == banc.IdDevoir));
        (await ModalesDeTest.AttendreAsync<ModificationsNonEnregistreesViewModel>()).AbandonnerCommand.Execute(null);
        await tache;

        Assert.Equal(banc.IdDevoir, banc.Vm.EvaluationSelectionnee!.Id);
        Assert.Empty(banc.Notes.Lots);
        Assert.False(banc.Vm.ADesModifications);
        Assert.Null(banc.NoteEnregistree(banc.IdInterro, banc.Boubacar));
    }

    [Fact]
    public async Task Enregistrer_dans_la_modale_ecrit_puis_change_d_evaluation()
    {
        var banc = await BancNotes.CreerAsync();
        banc.Ligne(banc.Boubacar).Texte = "6";

        var tache = banc.Vm.SelectionnerEvaluationCommand.ExecuteAsync(banc.Vm.Evaluations.Single(e => e.Id == banc.IdDevoir));
        (await ModalesDeTest.AttendreAsync<ModificationsNonEnregistreesViewModel>()).EnregistrerCommand.Execute(null);
        await tache;

        Assert.Equal(6m, banc.NoteEnregistree(banc.IdInterro, banc.Boubacar)!.Valeur);
        Assert.Equal(banc.IdDevoir, banc.Vm.EvaluationSelectionnee!.Id);
    }

    [Fact]
    public async Task Si_l_enregistrement_de_la_modale_echoue_on_reste_sur_l_evaluation_avec_ses_saisies()
    {
        var banc = await BancNotes.CreerAsync();
        banc.Ligne(banc.Boubacar).Texte = "6";
        banc.Notes.PanneEnregistrement = new InvalidOperationException("boom");

        var tache = banc.Vm.SelectionnerEvaluationCommand.ExecuteAsync(banc.Vm.Evaluations.Single(e => e.Id == banc.IdDevoir));
        (await ModalesDeTest.AttendreAsync<ModificationsNonEnregistreesViewModel>()).EnregistrerCommand.Execute(null);
        await tache;

        Assert.Equal(banc.IdInterro, banc.Vm.EvaluationSelectionnee!.Id);
        Assert.True(banc.Vm.ADesModifications);
        Assert.NotNull(banc.Vm.MessageEchec);
    }

    [Fact]
    public async Task Abandonner_les_modifications_demande_confirmation_puis_remet_l_etat_enregistre()
    {
        var banc = await BancNotes.CreerAsync();
        banc.Ligne(banc.Aminata).Texte = "9";
        banc.Ligne(banc.Boubacar).Texte = "6";

        var tache = banc.Vm.AbandonnerModificationsCommand.ExecuteAsync(null);
        var confirmation = await ModalesDeTest.AttendreAsync<ConfirmationViewModel>();
        Assert.Equal("Abandonner les modifications ?", confirmation.Titre);
        Assert.Equal("2 notes saisies seront remises dans leur état enregistré.", confirmation.Message);
        confirmation.ConfirmerCommand.Execute(null);
        await tache;

        Assert.False(banc.Vm.ADesModifications);
        Assert.Equal("7", banc.Ligne(banc.Aminata).Texte);
        Assert.Equal(string.Empty, banc.Ligne(banc.Boubacar).Texte);
        Assert.True(banc.Vm.ContexteModifiable);
    }
}
