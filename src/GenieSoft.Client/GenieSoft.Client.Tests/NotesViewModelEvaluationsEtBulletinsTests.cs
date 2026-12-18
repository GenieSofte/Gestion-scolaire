using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.ViewModels.Notes;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Évaluations, verrouillage, vue d'ensemble, historique et génération des bulletins de l'écran « Notes &amp; bulletins » (RAPPORT.md §110, lots 1B à 1G) : ajouter une évaluation validée de bout en bout,
/// verrouiller selon les droits (l'enseignant soumet, la direction valide) et reprendre après un échec à mi-chemin, lire le tableau en moyenne PROVISOIRE et OFFICIELLE, ouvrir l'historique, générer les
/// bulletins avec ses contrôles préalables. Chaque message de succès et d'échec est asserté mot pour mot.</summary>
[Collection("État applicatif statique séquentiel")]
public class NotesViewModelEvaluationsEtBulletinsTests : IDisposable
{
    public NotesViewModelEvaluationsEtBulletinsTests() => Nettoyer();

    public void Dispose() => Nettoyer();

    private static void Nettoyer()
    {
        ServiceModal.Instance.ModalActif = null;
        SessionUtilisateur.Fermer();
        ContexteSaisieNotes.Reinitialiser();
    }

    // =====================================================================================================
    // Ajouter une évaluation
    // =====================================================================================================

    [Fact]
    public async Task Ajouter_une_evaluation_la_cree_la_selectionne_et_annonce_le_succes()
    {
        var banc = await BancNotes.CreerAsync();

        var tache = banc.Vm.AjouterEvaluationCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<NouvelleEvaluationViewModel>();
        Assert.Equal("Période : du 01/09/2026 au 15/12/2026.", modale.RappelPeriode);

        modale.TypeSelectionne = modale.TypesDisponibles[0];
        modale.Nom = "  Devoir   2 ";
        modale.NoteMaximale = 20m;
        modale.Coefficient = 1m;
        modale.DateEvaluation = new DateTimeOffset(new DateTime(2026, 10, 20));
        await modale.CreerCommand.ExecuteAsync(null);
        await tache;

        var creation = Assert.Single(banc.Evaluations.Creations);
        Assert.Equal("Devoir 2", creation.Nom);
        Assert.Equal(new DateTime(2026, 10, 20), creation.DateEvaluation);
        Assert.Equal("Devoir 2", banc.Vm.EvaluationSelectionnee!.Nom);
        Assert.Equal("L'évaluation « Devoir 2 » a été ajoutée à 6ème A · Mathématiques.", banc.Vm.MessageConfirmation);
        Assert.Equal(3, banc.Vm.Evaluations.Count);
    }

    [Fact]
    public async Task La_modale_controle_chaque_champ_avec_son_message_et_n_appelle_rien_tant_que_c_est_invalide()
    {
        var banc = await BancNotes.CreerAsync();
        var tache = banc.Vm.AjouterEvaluationCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<NouvelleEvaluationViewModel>();

        modale.Nom = string.Empty;
        modale.Coefficient = 0m;
        modale.NoteMaximale = null;
        modale.DateEvaluation = new DateTimeOffset(new DateTime(2027, 2, 1));
        await modale.CreerCommand.ExecuteAsync(null);

        Assert.Equal("Sélectionnez un type d'évaluation.", modale.TypeErreur);
        Assert.Equal("Le nom de l'évaluation est obligatoire (ex. « Devoir 3 »).", modale.NomErreur);
        Assert.Equal("Le poids doit être supérieur à 0 et ne peut pas dépasser 999,99.", modale.CoefficientErreur);
        Assert.Equal("Le barème est obligatoire (ex. 20).", modale.NoteMaximaleErreur);
        Assert.Equal("La date doit être comprise entre le 01/09/2026 et le 15/12/2026.", modale.DateErreur);
        Assert.Empty(banc.Evaluations.Creations);

        modale.AnnulerCommand.Execute(null);
        await tache;
        Assert.Null(banc.Vm.MessageConfirmation);
        Assert.Equal(2, banc.Vm.Evaluations.Count);
    }

    [Fact]
    public async Task La_date_proposee_par_defaut_est_toujours_dans_la_periode()
    {
        var banc = await BancNotes.CreerAsync();
        var tache = banc.Vm.AjouterEvaluationCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<NouvelleEvaluationViewModel>();

        Assert.NotNull(modale.DateEvaluation);
        var jour = modale.DateEvaluation!.Value.Date;
        Assert.InRange(jour, new DateTime(2026, 9, 1), new DateTime(2026, 12, 15));

        modale.AnnulerCommand.Execute(null);
        await tache;
    }

    [Fact]
    public async Task Une_erreur_du_domaine_ou_une_panne_technique_est_montree_dans_la_modale_sans_texte_technique()
    {
        var banc = await BancNotes.CreerAsync();
        var tache = banc.Vm.AjouterEvaluationCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<NouvelleEvaluationViewModel>();
        modale.TypeSelectionne = modale.TypesDisponibles[0];
        modale.Nom = "Devoir 2";

        banc.Evaluations.PanneCreer = new DomainException("Vous n'avez pas le droit de créer une évaluation. Demandez à un administrateur de le faire.");
        await modale.CreerCommand.ExecuteAsync(null);
        Assert.Equal("Vous n'avez pas le droit de créer une évaluation. Demandez à un administrateur de le faire.", modale.MessageErreur);

        banc.Evaluations.PanneCreer = new InvalidOperationException("SQLite Error 5: 'database is locked'");
        await modale.CreerCommand.ExecuteAsync(null);
        Assert.Equal("L'évaluation n'a pas pu être créée. Aucune donnée n'a été modifiée. Réessayez.", modale.MessageErreur);
        Assert.DoesNotContain("SQLite", modale.MessageErreur);
        Assert.False(modale.EstEnCours);

        modale.AnnulerCommand.Execute(null);
        await tache;
        Assert.Null(banc.Vm.MessageConfirmation);
    }

    [Fact]
    public async Task Sans_le_droit_de_creation_l_ajout_est_refuse_sans_ouvrir_la_modale()
    {
        var banc = await BancNotes.CreerAsync([CodesPermission.NoteCreer]);

        Assert.False(banc.Vm.PeutAjouterEvaluation);
        await banc.Vm.AjouterEvaluationCommand.ExecuteAsync(null);

        Assert.Null(ServiceModal.Instance.ModalActif);
        Assert.Equal("Vous n'avez pas le droit de créer une évaluation. Demandez à un administrateur de le faire.", banc.Vm.MessageEchec);
    }

    [Fact]
    public async Task Ajouter_une_evaluation_avec_des_notes_non_enregistrees_demande_d_abord_ce_qu_il_faut_en_faire()
    {
        var banc = await BancNotes.CreerAsync();
        banc.Ligne(banc.Boubacar).Texte = "6";

        var tache = banc.Vm.AjouterEvaluationCommand.ExecuteAsync(null);
        (await ModalesDeTest.AttendreAsync<ModificationsNonEnregistreesViewModel>()).ResterCommand.Execute(null);
        await tache;

        Assert.Null(ServiceModal.Instance.ModalActif);
        Assert.Empty(banc.Evaluations.Creations);
        Assert.True(banc.Vm.ADesModifications);
    }

    // =====================================================================================================
    // Verrouiller : l'enseignant soumet, la direction valide
    // =====================================================================================================

    [Fact]
    public async Task La_direction_verrouille_avec_un_recapitulatif_puis_soumet_et_valide_en_une_confirmation()
    {
        var banc = await BancNotes.CreerAsync(preparer: b => b.Notes.Liste.Add(new NoteApiDto(Guid.NewGuid(), b.IdInterro, b.Zeinabou, null, true)));

        Assert.Equal(ModeVerrouillage.Verrouiller, banc.Vm.ModeAction);
        Assert.Equal("Verrouiller…", banc.Vm.LibelleAction);

        var tache = banc.Vm.VerrouillerCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<VerrouillerEvaluationViewModel>();
        modale.NotesVerifiees = true;

        Assert.Equal("Verrouiller « Interrogation » ?", modale.Titre);
        Assert.Equal("Après verrouillage, ces notes comptent dans les moyennes officielles. Pour corriger ensuite, il faudra la rouvrir avec un mot de passe et un motif.", modale.Consigne);
        Assert.Equal(["1 note saisie", "1 absent (compté 0)", "1 manquante (non comptée)", "Moyenne de l'évaluation : 3,5 / 10"], modale.Recapitulatif);
        Assert.Equal(["1 élève n'a pas de note : elle ne comptera pas dans la moyenne."], modale.Avertissements);
        Assert.Empty(banc.Evaluations.Appels);

        await modale.ConfirmerCommand.ExecuteAsync(null);
        await tache;

        Assert.Equal(["soumettre", "valider"], banc.Evaluations.Appels);
        Assert.Equal(StatutEvaluationApi.Validee, banc.Statut(banc.IdInterro));
        Assert.Equal("« Interrogation » est verrouillée. Ses notes comptent désormais dans les moyennes.", banc.Vm.MessageConfirmation);
        Assert.True(banc.Vm.EvaluationSelectionnee!.EstVerrouillee);
        Assert.True(banc.Vm.EstEnLectureSeule);
        Assert.False(banc.Vm.AUneAction);
    }

    [Fact]
    public async Task Un_enseignant_ne_peut_que_soumettre_et_l_evaluation_attend_alors_la_validation_de_la_direction()
    {
        var banc = await BancNotes.CreerAsync(BancNotes.Enseignant);

        Assert.Equal(ModeVerrouillage.Soumettre, banc.Vm.ModeAction);
        Assert.Equal("Soumettre pour validation…", banc.Vm.LibelleAction);

        var tache = banc.Vm.VerrouillerCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<VerrouillerEvaluationViewModel>();
        modale.NotesVerifiees = true;
        Assert.Equal("Soumettre « Interrogation » à validation ?", modale.Titre);
        await modale.ConfirmerCommand.ExecuteAsync(null);
        await tache;

        Assert.Equal(["soumettre"], banc.Evaluations.Appels); // jamais « valider » : il n'en a pas le droit
        Assert.Equal(StatutEvaluationApi.Soumise, banc.Statut(banc.IdInterro));
        Assert.Equal("« Interrogation » est soumise à validation.", banc.Vm.MessageConfirmation);
        Assert.True(banc.Vm.EvaluationSelectionnee!.EstAValider);
        Assert.Equal("À valider", banc.Vm.EvaluationSelectionnee.EtatLibelle);
        Assert.True(banc.Vm.EnAttenteDeValidation);
        Assert.Null(banc.Vm.ModeAction);
        Assert.True(banc.Vm.BarreActionsVisible);        // elle reste modifiable tant qu'elle n'est pas validée
        Assert.False(banc.Vm.EstEnLectureSeule);
    }

    [Fact]
    public async Task Un_enseignant_ne_peut_pas_valider_une_evaluation_soumise_et_le_message_le_dit()
    {
        var banc = await BancNotes.CreerAsync(BancNotes.Enseignant, preparer: b => b.ChangerStatut(b.IdInterro, StatutEvaluationApi.Soumise));

        Assert.Null(banc.Vm.ModeAction);
        await banc.Vm.VerrouillerCommand.ExecuteAsync(null);

        Assert.Equal("« Interrogation » attend la validation de la direction. Vous n'avez pas le droit de valider une évaluation. Demandez à un administrateur de le faire.", banc.Vm.MessageEchec);
        Assert.Null(ServiceModal.Instance.ModalActif);
        Assert.Empty(banc.Evaluations.Appels);
    }

    [Fact]
    public async Task La_direction_valide_une_evaluation_deja_soumise_sans_la_soumettre_de_nouveau()
    {
        var banc = await BancNotes.CreerAsync(preparer: b => b.ChangerStatut(b.IdInterro, StatutEvaluationApi.Soumise));

        Assert.Equal(ModeVerrouillage.Valider, banc.Vm.ModeAction);
        Assert.Equal("Valider…", banc.Vm.LibelleAction);

        var tache = banc.Vm.VerrouillerCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<VerrouillerEvaluationViewModel>();
        modale.NotesVerifiees = true;
        Assert.Equal("Valider « Interrogation » ?", modale.Titre);
        await modale.ConfirmerCommand.ExecuteAsync(null);
        await tache;

        Assert.Equal(["valider"], banc.Evaluations.Appels);
        Assert.Equal("« Interrogation » est validée. Ses notes comptent désormais dans les moyennes.", banc.Vm.MessageConfirmation);
    }

    [Fact]
    public async Task Un_verrouillage_interrompu_a_mi_chemin_ne_bloque_plus_l_evaluation_et_la_reprise_repart_de_la_ou_elle_s_est_arretee()
    {
        var banc = await BancNotes.CreerAsync();
        banc.Evaluations.PanneValider = new InvalidOperationException("SQLite Error 5: 'database is locked'");

        var tache = banc.Vm.VerrouillerCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<VerrouillerEvaluationViewModel>();
        modale.NotesVerifiees = true;

        await modale.ConfirmerCommand.ExecuteAsync(null); // « soumettre » réussit, « valider » échoue
        Assert.Equal("Le verrouillage de « Interrogation » n'a pas abouti. L'évaluation reste modifiable. Réessayez.", modale.MessageErreur);
        Assert.DoesNotContain("SQLite", modale.MessageErreur);
        Assert.Equal(StatutEvaluationApi.Soumise, banc.Statut(banc.IdInterro));
        Assert.False(modale.EstEnCours);

        await modale.ConfirmerCommand.ExecuteAsync(null); // reprise dans la même modale : « soumettre » est sans effet, « valider » réussit
        await tache;

        Assert.Equal(["soumettre", "valider", "soumettre", "valider"], banc.Evaluations.Appels);
        Assert.Equal(StatutEvaluationApi.Validee, banc.Statut(banc.IdInterro));
        Assert.Equal("« Interrogation » est verrouillée. Ses notes comptent désormais dans les moyennes.", banc.Vm.MessageConfirmation);
    }

    [Fact]
    public async Task Apres_un_echec_a_mi_chemin_l_ecran_affiche_A_valider_et_propose_Valider_au_lieu_de_rester_bloque()
    {
        var banc = await BancNotes.CreerAsync();
        banc.Evaluations.PanneValider = new InvalidOperationException("boom");

        var tache = banc.Vm.VerrouillerCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<VerrouillerEvaluationViewModel>();
        modale.NotesVerifiees = true;
        await modale.ConfirmerCommand.ExecuteAsync(null);
        modale.AnnulerCommand.Execute(null);
        await tache;

        Assert.True(banc.Vm.EvaluationSelectionnee!.EstAValider);
        Assert.Equal(ModeVerrouillage.Valider, banc.Vm.ModeAction); // avant : « Verrouiller » rappelait « soumettre », refusé à jamais
        Assert.Null(banc.Vm.MessageConfirmation);
    }

    [Fact]
    public async Task Verrouiller_avec_des_notes_non_enregistrees_ou_sans_aucune_note_est_refuse_avec_un_message_clair()
    {
        var banc = await BancNotes.CreerAsync();
        banc.Ligne(banc.Boubacar).Texte = "6";

        await banc.Vm.VerrouillerCommand.ExecuteAsync(null);
        Assert.Equal("Enregistrez vos modifications avant de verrouiller « Interrogation ».", banc.Vm.MessageEchec);
        Assert.Null(ServiceModal.Instance.ModalActif);

        var vide = await BancNotes.CreerAsync(preparer: b => b.Notes.Liste.RemoveAll(n => n.EvaluationId == b.IdInterro));
        await vide.Vm.VerrouillerCommand.ExecuteAsync(null);
        Assert.Equal("« Interrogation » ne contient aucune note : il n'y a rien à verrouiller.", vide.Vm.MessageEchec);
        Assert.Null(ServiceModal.Instance.ModalActif);
    }

    [Fact]
    public async Task Annuler_dans_la_modale_de_verrouillage_ne_change_rien()
    {
        var banc = await BancNotes.CreerAsync();

        var tache = banc.Vm.VerrouillerCommand.ExecuteAsync(null);
        (await ModalesDeTest.AttendreAsync<VerrouillerEvaluationViewModel>()).AnnulerCommand.Execute(null);
        await tache;

        Assert.Empty(banc.Evaluations.Appels);
        Assert.Equal(StatutEvaluationApi.Brouillon, banc.Statut(banc.IdInterro));
        Assert.Null(banc.Vm.MessageConfirmation);
        Assert.Null(banc.Vm.MessageEchec);
    }

    // =====================================================================================================
    // Vue d'ensemble de la matière : moyenne provisoire et moyenne officielle
    // =====================================================================================================

    [Fact]
    public async Task La_vue_d_ensemble_distingue_la_moyenne_provisoire_de_la_moyenne_officielle_du_bulletin()
    {
        var banc = await BancNotes.CreerAsync();

        banc.Vm.AfficherVueEnsembleCommand.Execute(null);

        Assert.True(banc.Vm.VueEnsembleAffichee);
        Assert.False(banc.Vm.ModeSaisieAffiche);
        Assert.Equal("1 évaluation verrouillée sur 2 dans la moyenne officielle", banc.Vm.VueEnsembleRetenues);

        var aminata = banc.Vm.LignesVueEnsemble.Single(l => l.EleveId == banc.Aminata);
        Assert.Equal(["10", "7"], aminata.Cellules.Select(c => c.Texte));
        Assert.Equal("12", aminata.MoyenneProvisoire); // (10/20 + 7/10) ramenés sur 20 : (10 + 14) / 2
        Assert.Equal("10", aminata.MoyenneOfficielle);  // seule « Devoir 1 », verrouillée, compte au bulletin

        var boubacar = banc.Vm.LignesVueEnsemble.Single(l => l.EleveId == banc.Boubacar);
        Assert.Equal(["16", "—"], boubacar.Cellules.Select(c => c.Texte));
        Assert.Equal("16", boubacar.MoyenneProvisoire);
        Assert.Equal("16", boubacar.MoyenneOfficielle);

        var zeinabou = banc.Vm.LignesVueEnsemble.Single(l => l.EleveId == banc.Zeinabou);
        Assert.Equal("—", zeinabou.MoyenneProvisoire); // aucune note : exclu, pas un zéro
        Assert.Equal("—", zeinabou.MoyenneOfficielle);

        Assert.Equal("14 / 20", banc.Vm.VueEnsembleMoyenne);
        Assert.Equal("16 / 20", banc.Vm.VueEnsembleMeilleure);
        Assert.Equal("12 / 20", banc.Vm.VueEnsemblePlusFaible);
    }

    [Fact]
    public async Task Dans_la_vue_d_ensemble_une_absence_s_affiche_Abs_et_compte_zero()
    {
        var banc = await BancNotes.CreerAsync(preparer: b => b.Notes.Liste.Add(new NoteApiDto(Guid.NewGuid(), b.IdDevoir, b.Zeinabou, null, true)));

        banc.Vm.AfficherVueEnsembleCommand.Execute(null);

        var zeinabou = banc.Vm.LignesVueEnsemble.Single(l => l.EleveId == banc.Zeinabou);
        Assert.Equal("Abs.", zeinabou.Cellules[0].Texte);
        Assert.True(zeinabou.Cellules[0].EstAbsent);
        Assert.Equal("0", zeinabou.MoyenneOfficielle);
    }

    [Fact]
    public async Task La_vue_d_ensemble_suit_un_enregistrement_et_revenir_a_la_saisie_conserve_les_notes_tapees()
    {
        var banc = await BancNotes.CreerAsync();
        banc.Ligne(banc.Boubacar).Texte = "6";

        banc.Vm.AfficherVueEnsembleCommand.Execute(null);
        banc.Vm.AfficherSaisieCommand.Execute(null);
        Assert.Equal("6", banc.Ligne(banc.Boubacar).Texte);
        Assert.True(banc.Vm.ADesModifications);

        await banc.Vm.EnregistrerCommand.ExecuteAsync(null);
        banc.Vm.AfficherVueEnsembleCommand.Execute(null);

        Assert.Equal(["16", "6"], banc.Vm.LignesVueEnsemble.Single(l => l.EleveId == banc.Boubacar).Cellules.Select(c => c.Texte));
    }

    // =====================================================================================================
    // Historique
    // =====================================================================================================

    private static EntreeHistoriqueNote Entree(BancNotes banc, Guid eleve, string action, decimal? ancienne, decimal? nouvelle, string auteur = "Mariama Issa", string? motif = null) =>
        new(Guid.NewGuid(), eleve, action, ancienne, nouvelle, motif, Guid.NewGuid(), auteur, new DateTime(2026, 10, 15, 8, 30, 0, DateTimeKind.Utc));

    [Fact]
    public async Task L_historique_d_une_evaluation_est_lisible_sans_aucun_code_technique()
    {
        var banc = await BancNotes.CreerAsync();
        banc.Historique.Entrees.AddRange(
        [
            Entree(banc, banc.Aminata, "modification", 7m, 8m),
            Entree(banc, banc.Aminata, "creation", null, 7m),
            Entree(banc, banc.Boubacar, "absence", null, null, "Halima Issoufou"),
            Entree(banc, banc.Zeinabou, "retrait", 5m, null),
        ]);

        var tache = banc.Vm.VoirHistoriqueEvaluationCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<HistoriqueNotesViewModel>();

        Assert.Equal("Historique · Interrogation", modale.Titre);
        Assert.Equal("Notes de « Interrogation »", modale.SousTitre);
        Assert.Equal((banc.IdInterro, (Guid?)null, 201), banc.Historique.Appels.Single());
        Assert.Equal(["Modification", "Première saisie", "Marqué absent", "Remis à « non noté »"], modale.Lignes.Select(l => l.Action));
        Assert.Equal(["7 → 8", "Non noté → 7", "Non noté → Absent", "5 → Non noté"], modale.Lignes.Select(l => l.Changement));
        Assert.Equal(["Aminata Souleymane", "Aminata Souleymane", "Boubacar Issa", "Zeinabou Moussa"], modale.Lignes.Select(l => l.Eleve));
        Assert.Equal("Halima Issoufou", modale.Lignes[2].Auteur);
        Assert.DoesNotContain(modale.Lignes, l => l.Action is "creation" or "retrait" or "absence" or "modification");
        Assert.False(modale.EstVide);
        Assert.False(modale.Tronque);

        modale.TerminerCommand.Execute(null);
        await tache;
        Assert.Null(ServiceModal.Instance.ModalActif);
    }

    [Fact]
    public async Task L_historique_d_une_note_ne_porte_que_sur_cet_eleve_et_ne_repete_pas_son_nom()
    {
        var banc = await BancNotes.CreerAsync();
        banc.Historique.Entrees.AddRange([Entree(banc, banc.Aminata, "creation", null, 7m), Entree(banc, banc.Boubacar, "creation", null, 6m)]);

        banc.Ligne(banc.Aminata).VoirHistoriqueCommand.Execute(null);
        var modale = await ModalesDeTest.AttendreAsync<HistoriqueNotesViewModel>();

        Assert.Equal("Historique · Aminata Souleymane", modale.Titre);
        Assert.Equal("Note de Aminata Souleymane dans « Interrogation »", modale.SousTitre);
        Assert.Equal((banc.IdInterro, (Guid?)banc.Aminata, 201), banc.Historique.Appels.Single());
        var ligne = Assert.Single(modale.Lignes);
        Assert.Null(ligne.Eleve);
        Assert.False(ligne.AUnEleve);
    }

    [Fact]
    public async Task Un_historique_vide_le_dit_et_une_panne_a_son_propre_message()
    {
        var banc = await BancNotes.CreerAsync();

        var tache = banc.Vm.VoirHistoriqueEvaluationCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<HistoriqueNotesViewModel>();
        Assert.True(modale.EstVide);
        Assert.Equal("Aucune modification n'a encore été enregistrée pour ces notes.", modale.MessageVide);
        modale.TerminerCommand.Execute(null);
        await tache;

        banc.Historique.Panne = new InvalidOperationException("SQLite Error 5: 'database is locked'");
        await banc.Vm.VoirHistoriqueEvaluationCommand.ExecuteAsync(null);
        Assert.Null(ServiceModal.Instance.ModalActif);
        Assert.Equal("L'historique n'a pas pu être chargé. Réessayez.", banc.Vm.MessageEchec);
    }

    [Fact]
    public async Task Un_long_historique_est_borne_a_deux_cents_lignes_et_le_dit()
    {
        var banc = await BancNotes.CreerAsync();
        banc.Historique.Entrees.AddRange(Enumerable.Range(0, 250).Select(_ => Entree(banc, banc.Aminata, "modification", 1m, 2m)));

        var tache = banc.Vm.VoirHistoriqueEvaluationCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<HistoriqueNotesViewModel>();

        Assert.Equal(200, modale.Lignes.Count);
        Assert.True(modale.Tronque);
        Assert.Equal("Seules les 200 modifications les plus récentes sont affichées.", modale.MessageTronque);
        modale.TerminerCommand.Execute(null);
        await tache;
    }

    // =====================================================================================================
    // Onglet « Bulletins »
    // =====================================================================================================

    private static BulletinApiDto Bulletin(BancNotes banc, Guid eleve, StatutBulletinApi statut, decimal? moyenneClasse = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), banc.IdPeriode, eleve, banc.IdClasse, 1, statut, [],
            moyenneClasse is null ? null : new SyntheseBulletinApiDto(Guid.NewGuid(), 12m, moyenneClasse, 1, 3, null, null));

    [Fact]
    public async Task Le_tableau_de_generation_ne_compte_que_les_classes_de_l_annee_de_la_periode()
    {
        var banc = await BancNotes.CreerAsync(preparer: b => b.Bulletins.Liste.AddRange(
        [
            Bulletin(b, b.Aminata, StatutBulletinApi.Publie, 11.5m),
            Bulletin(b, b.Boubacar, StatutBulletinApi.Genere, 11.5m),
        ]));
        await banc.Vm.ChargementBulletins;

        var ligne = Assert.Single(banc.Vm.LignesBulletins); // « 5ème B » (autre année) n'y figure pas
        Assert.Equal("6ème A", ligne.Classe);
        Assert.Equal("Partiellement publiés", ligne.StatutLibelle);
        Assert.True(ligne.EstPartiellementPublie);
        Assert.Equal("11,5", ligne.MoyenneAffichee);
        Assert.Equal(2, ligne.NombreBulletins);
        Assert.Equal("Régénérer", ligne.LibelleBouton);
        Assert.Equal("2 / 3", banc.Vm.StatBulletinsGeneres);
        Assert.Equal("0 / 1", banc.Vm.StatClassesPubliees);
    }

    [Fact]
    public async Task Bulletins_generes_compte_les_eleves_distincts_pas_les_fichiers()
    {
        var banc = await BancNotes.CreerAsync(preparer: b => b.Bulletins.Liste.AddRange(
        [
            Bulletin(b, b.Aminata, StatutBulletinApi.Genere, 11.5m),
            Bulletin(b, b.Aminata, StatutBulletinApi.Genere, 11.5m),
            Bulletin(b, b.Aminata, StatutBulletinApi.Publie, 11.5m),
        ]));
        await banc.Vm.ChargementBulletins;

        Assert.Equal("1 / 3", banc.Vm.StatBulletinsGeneres);
        Assert.Equal(1, Assert.Single(banc.Vm.LignesBulletins).NombreBulletins);
    }

    [Fact]
    public async Task Une_classe_sans_bulletin_est_non_generee()
    {
        var banc = await BancNotes.CreerAsync();
        await banc.Vm.ChargementBulletins;

        var ligne = Assert.Single(banc.Vm.LignesBulletins);
        Assert.True(ligne.EstNonGenere);
        Assert.Equal("Non généré", ligne.StatutLibelle);
        Assert.Equal("Générer", ligne.LibelleBouton);
        Assert.Equal("0 / 3", banc.Vm.StatBulletinsGeneres);
        Assert.Equal("—", ligne.MoyenneAffichee);
    }

    [Fact]
    public async Task Une_lecture_impossible_des_bulletins_a_son_message_et_Reessayer_recharge()
    {
        var banc = await BancNotes.CreerAsync(preparer: b => b.Bulletins.PanneLecture = new InvalidOperationException("SQLite Error 5: 'database is locked'"));
        await banc.Vm.ChargementBulletins;

        Assert.Equal("Les bulletins de Trimestre 1 n'ont pas pu être chargés.", banc.Vm.ErreurBulletins);
        Assert.DoesNotContain("SQLite", banc.Vm.ErreurBulletins);

        banc.Bulletins.PanneLecture = null;
        await banc.Vm.ReessayerBulletinsCommand.ExecuteAsync(null);

        Assert.Null(banc.Vm.ErreurBulletins);
        Assert.Single(banc.Vm.LignesBulletins);
    }

    [Fact]
    public async Task Sans_le_droit_de_generer_la_generation_est_refusee_sans_rien_appeler()
    {
        var banc = await BancNotes.CreerAsync(BancNotes.Enseignant);
        await banc.Vm.ChargementBulletins;

        await banc.Vm.GenererPourClasseCommand.ExecuteAsync(banc.Vm.LignesBulletins.Single());

        Assert.Equal("Vous n'avez pas le droit de générer les bulletins. Demandez à un administrateur de le faire.", banc.Vm.MessageEchec);
        Assert.Empty(banc.Syntheses.Appels);
        Assert.Empty(banc.Bulletins.Generations);
    }

    [Fact]
    public async Task Hors_ligne_l_ecran_le_dit_avant_le_clic_et_la_generation_est_refusee_avec_son_message()
    {
        var banc = await BancNotes.CreerAsync(preparer: b => b.DerniereSynchroReussie = false);
        await banc.Vm.ChargementBulletins;

        Assert.True(banc.Vm.GenerationHorsLigne);
        await banc.Vm.GenererPourClasseCommand.ExecuteAsync(banc.Vm.LignesBulletins.Single());

        Assert.Equal("La génération des bulletins demande une connexion. Vos notes sont enregistrées sur ce poste ; réessayez une fois connecté.", banc.Vm.MessageEchec);
        Assert.Empty(banc.Syntheses.Appels);

        banc.DerniereSynchroReussie = true;
        banc.Vm.ActualiserConnexion();
        Assert.False(banc.Vm.GenerationHorsLigne);
    }

    [Fact]
    public async Task Session_expiree_le_bandeau_demande_de_se_reconnecter_au_lieu_de_dire_hors_ligne()
    {
        var banc = await BancNotes.CreerAsync(preparer: b => { b.DerniereSynchroReussie = false; b.CauseEchec = CauseEchecSynchro.Session; });
        await banc.Vm.ChargementBulletins;

        Assert.True(banc.Vm.GenerationHorsLigne);
        Assert.Equal(NotesViewModel.MessageSessionExpiree, banc.Vm.MessageGenerationImpossible);

        banc.CauseEchec = CauseEchecSynchro.HorsLigne;
        banc.Vm.ActualiserConnexion();
        Assert.Equal(NotesViewModel.MessageHorsLigne, banc.Vm.MessageGenerationImpossible);
    }

    [Fact]
    public async Task Sans_aucune_evaluation_verrouillee_il_n_y_a_rien_a_calculer_et_on_ne_genere_pas_de_bulletins_vides()
    {
        var banc = await BancNotes.CreerAsync(preparer: b => b.ChangerStatut(b.IdDevoir, StatutEvaluationApi.Brouillon));
        await banc.Vm.ChargementBulletins;

        await banc.Vm.GenererPourClasseCommand.ExecuteAsync(banc.Vm.LignesBulletins.Single());

        Assert.Equal(
            "Aucune évaluation n'est verrouillée pour 6ème A sur Trimestre 1 : il n'y a rien à calculer. Verrouillez d'abord les évaluations dans l'onglet « Saisie des notes ».",
            banc.Vm.MessageEchec);
        Assert.Empty(banc.Syntheses.Appels);
    }

    [Fact]
    public async Task Une_premiere_generation_sans_avertissement_se_fait_directement_synthese_puis_bulletins()
    {
        var banc = await BancNotes.CreerAsync(preparer: b => b.ChangerStatut(b.IdInterro, StatutEvaluationApi.Validee));
        await banc.Vm.ChargementBulletins;

        await banc.Vm.GenererPourClasseCommand.ExecuteAsync(banc.Vm.LignesBulletins.Single());

        Assert.Null(ServiceModal.Instance.ModalActif); // première génération, rien à signaler : pas de modale
        Assert.Equal((banc.IdClasse, banc.IdPeriode), Assert.Single(banc.Syntheses.Appels));
        Assert.Equal((banc.IdClasse, banc.IdPeriode), Assert.Single(banc.Bulletins.Generations));
        Assert.Equal("Les bulletins de 6ème A sont générés (3).", banc.Vm.MessageConfirmation);
        Assert.Equal("Générés", banc.Vm.LignesBulletins.Single().StatutLibelle);
        Assert.False(banc.Vm.EstChargementBulletins);
    }

    [Fact]
    public async Task Les_evaluations_non_verrouillees_et_les_modifications_non_synchronisees_sont_annoncees_avant_de_generer()
    {
        var banc = await BancNotes.CreerAsync(preparer: b => b.Changements.EnAttente = 7);
        await banc.Vm.ChargementBulletins;

        var tache = banc.Vm.GenererPourClasseCommand.ExecuteAsync(banc.Vm.LignesBulletins.Single());
        var confirmation = await ModalesDeTest.AttendreAsync<ConfirmationViewModel>();

        // Travail 22b : la classe n'est pas complète (une évaluation non verrouillée) : une seule fenêtre dit ce qui manque, puis les avertissements.
        Assert.Equal("6ème A n'est pas complète", confirmation.Titre);
        Assert.Equal("Générer quand même", confirmation.TexteConfirmer);
        Assert.Equal("Compléter d'abord", confirmation.TexteAnnuler);
        Assert.EndsWith(
            "1 évaluation n'est pas verrouillée : elle ne comptera pas dans les bulletins. " +
            "7 modifications de ce poste ne sont pas encore synchronisées : le bulletin pourrait ne pas en tenir compte.",
            confirmation.Message);
        Assert.Empty(banc.Syntheses.Appels);

        confirmation.AnnulerCommand.Execute(null);
        await tache;
        Assert.Empty(banc.Syntheses.Appels);
        Assert.Null(banc.Vm.MessageConfirmation);
    }

    [Fact]
    public async Task Confirmer_l_avertissement_lance_la_generation()
    {
        var banc = await BancNotes.CreerAsync(preparer: b => b.Changements.EnAttente = 1);
        await banc.Vm.ChargementBulletins;

        var tache = banc.Vm.GenererPourClasseCommand.ExecuteAsync(banc.Vm.LignesBulletins.Single());
        var confirmation = await ModalesDeTest.AttendreAsync<ConfirmationViewModel>();
        Assert.Contains("1 modification de ce poste n'est pas encore synchronisée", confirmation.Message);
        await confirmation.ConfirmerCommand.ExecuteAsync(null);
        await tache;

        Assert.Single(banc.Bulletins.Generations);
        Assert.Equal("Les bulletins de 6ème A sont générés (3).", banc.Vm.MessageConfirmation);
    }

    [Fact]
    public async Task Regenerer_des_bulletins_existants_demande_confirmation_et_explique_ce_qui_va_se_passer()
    {
        var banc = await BancNotes.CreerAsync(preparer: b =>
        {
            b.ChangerStatut(b.IdInterro, StatutEvaluationApi.Validee);
            b.Bulletins.Liste.Add(Bulletin(b, b.Aminata, StatutBulletinApi.Publie, 11m));
        });
        await banc.Vm.ChargementBulletins;

        var tache = banc.Vm.GenererPourClasseCommand.ExecuteAsync(banc.Vm.LignesBulletins.Single());
        var confirmation = await ModalesDeTest.AttendreAsync<ConfirmationViewModel>();

        Assert.Equal("Régénérer les bulletins de 6ème A ?", confirmation.Titre);
        Assert.Equal(
            "De nouvelles versions des bulletins de cette période vont être créées : les moyennes et les rangs sont recalculés, et les bulletins déjà publiés passent à l'état « Corrigé ».",
            confirmation.Message);

        await confirmation.ConfirmerCommand.ExecuteAsync(null);
        await tache;
        Assert.Single(banc.Bulletins.Generations);
    }

    [Fact]
    public async Task Une_generation_ratee_a_son_message_selon_la_cause_et_jamais_un_texte_technique()
    {
        var banc = await BancNotes.CreerAsync(preparer: b => b.ChangerStatut(b.IdInterro, StatutEvaluationApi.Validee));
        await banc.Vm.ChargementBulletins;
        var ligne = banc.Vm.LignesBulletins.Single();

        banc.Bulletins.PanneGeneration = new System.Net.Http.HttpRequestException("Connection refused (localhost:5000)");
        await banc.Vm.GenererPourClasseCommand.ExecuteAsync(ligne);
        Assert.Equal("La génération des bulletins de 6ème A demande une connexion. Vos notes sont enregistrées sur ce poste ; réessayez une fois connecté.", banc.Vm.MessageEchec);
        Assert.DoesNotContain("localhost", banc.Vm.MessageEchec);

        banc.Bulletins.PanneGeneration = new AppelApiEchoueException("Aucun gabarit de bulletin par défaut n'est disponible.");
        await banc.Vm.GenererPourClasseCommand.ExecuteAsync(ligne);
        Assert.Equal("La génération des bulletins de 6ème A n'a pas abouti : Aucun gabarit de bulletin par défaut n'est disponible.", banc.Vm.MessageEchec);

        banc.Bulletins.PanneGeneration = new InvalidOperationException("NullReference at Handler.cs:line 88");
        await banc.Vm.GenererPourClasseCommand.ExecuteAsync(ligne);
        Assert.Equal("La génération des bulletins de 6ème A n'a pas abouti. Réessayez.", banc.Vm.MessageEchec);
        Assert.DoesNotContain("Handler", banc.Vm.MessageEchec);
        Assert.False(banc.Vm.EstChargementBulletins);
        Assert.Null(banc.Vm.MessageConfirmation);
    }

    [Fact]
    public async Task Changer_de_periode_relit_les_bulletins_de_cette_periode()
    {
        var banc = await BancNotes.CreerAsync();
        await banc.Vm.ChargementBulletins;
        Assert.Equal("0 / 3", banc.Vm.StatBulletinsGeneres);
        banc.Bulletins.Liste.Add(new BulletinApiDto(Guid.NewGuid(), Guid.NewGuid(), banc.IdPeriodeSuivante, banc.Aminata, banc.IdClasse, 1, StatutBulletinApi.Publie, [], null));

        banc.Vm.PeriodeSelectionnee = banc.Vm.PeriodesDisponibles.Single(p => p.Id == banc.IdPeriodeSuivante);
        await banc.Vm.ChargementBulletins;

        Assert.Equal("1 / 3", banc.Vm.StatBulletinsGeneres);
        Assert.Equal("Période : Trimestre 2", banc.Vm.RappelPeriode);
    }
}
