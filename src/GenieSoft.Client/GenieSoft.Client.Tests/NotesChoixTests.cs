using System;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.ViewModels.Notes;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Neutraliser une note et annuler une évaluation, sur l'écran « Notes &amp; bulletins » (RAPPORT.md §120) : jamais de suppression, un motif
/// obligatoire, une note ou une évaluation qui reste visible mais ne compte plus, et les droits (l'enseignant avant le verrouillage, la direction
/// ensuite). Chaque message de succès et d'échec est asserté mot pour mot. Le banc (<see cref="BancNotes"/>) : « Devoir 1 » verrouillé (Aminata 10,
/// Boubacar 16, sur 20) et « Interrogation » en brouillon (Aminata 7, sur 10).</summary>
[Collection("État applicatif statique séquentiel")]
public class NotesChoixTests : IDisposable
{
    public NotesChoixTests() => Nettoyer();

    public void Dispose() => Nettoyer();

    private static void Nettoyer()
    {
        ServiceModal.Instance.ModalActif = null;
        SessionUtilisateur.Fermer();
        ContexteSaisieNotes.Reinitialiser();
    }

    /// <summary>L'enseignant : saisit, modifie une note, crée, modifie et soumet une évaluation.</summary>
    private static readonly string[] Enseignant =
    [
        CodesPermission.NoteCreer, CodesPermission.NoteModifier, CodesPermission.EvaluationCreer, CodesPermission.EvaluationModifier, CodesPermission.EvaluationSoumettre,
    ];

    /// <summary>La direction : tout cela, et valide (donc verrouille) les évaluations.</summary>
    private static readonly string[] Direction = [.. Enseignant, CodesPermission.EvaluationValider];

    private static Task ChoisirAsync(BancNotes banc, Guid evaluationId) =>
        banc.Vm.SelectionnerEvaluationCommand.ExecuteAsync(banc.Vm.Evaluations.Single(e => e.Id == evaluationId));

    // =====================================================================================================
    // Neutraliser une note
    // =====================================================================================================

    [Fact]
    public async Task Neutraliser_une_note_demande_un_motif_puis_la_barre_et_annonce_le_succes()
    {
        var banc = await BancNotes.CreerAsync(Enseignant);
        await ChoisirAsync(banc, banc.IdInterro);
        var ligne = banc.Ligne(banc.Aminata);
        Assert.True(ligne.PeutNeutraliser);

        var tache = ligne.NeutraliserCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<NeutraliserNoteViewModel>();
        Assert.Contains("La note de Aminata Souleymane (7) restera visible", modale.Description);
        modale.MotifIndex = modale.Motifs.ToList().IndexOf("Fraude");
        modale.ConfirmerCommand.Execute(null);
        await tache;

        var (noteId, motif) = Assert.Single(banc.Choix.Neutralisations);
        Assert.Equal(banc.NoteEnregistree(banc.IdInterro, banc.Aminata)!.Id, noteId);
        Assert.Equal("Fraude", motif);
        var apres = banc.Ligne(banc.Aminata);
        Assert.True(apres.EstNeutralisee);
        Assert.Equal("Neutralisée", apres.EtatLibelle);
        Assert.Equal("Neutralisée : Fraude", apres.InfoNeutralisation);
        Assert.False(apres.EstEditable);
        Assert.Equal("La note de Aminata Souleymane (7) est neutralisée : elle ne compte plus. Motif : Fraude.", banc.Vm.MessageConfirmation);
    }

    [Fact]
    public async Task Le_motif_est_obligatoire_et_annuler_la_modale_ne_neutralise_rien()
    {
        var banc = await BancNotes.CreerAsync(Enseignant);
        await ChoisirAsync(banc, banc.IdInterro);

        var tache = banc.Ligne(banc.Aminata).NeutraliserCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<NeutraliserNoteViewModel>();
        modale.ConfirmerCommand.Execute(null);
        Assert.Equal("Choisissez le motif de la neutralisation.", modale.MotifErreur);

        modale.MotifIndex = modale.Motifs.ToList().IndexOf("Autre");
        modale.ConfirmerCommand.Execute(null);
        Assert.Equal("Précisez le motif (ex. « note reportée sur une autre évaluation »).", modale.PrecisionErreur);
        Assert.True(modale.PrecisionObligatoire);

        modale.AnnulerCommand.Execute(null);
        await tache;

        Assert.Empty(banc.Choix.Neutralisations);
        Assert.False(banc.Ligne(banc.Aminata).EstNeutralisee);
        Assert.Null(banc.Vm.MessageConfirmation);
    }

    [Fact]
    public async Task Un_motif_autre_garde_sa_precision()
    {
        var banc = await BancNotes.CreerAsync(Enseignant);
        await ChoisirAsync(banc, banc.IdInterro);

        var tache = banc.Ligne(banc.Aminata).NeutraliserCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<NeutraliserNoteViewModel>();
        modale.MotifIndex = modale.Motifs.ToList().IndexOf("Autre");
        modale.Precision = "  reportée sur le devoir 2  ";
        modale.ConfirmerCommand.Execute(null);
        await tache;

        Assert.Equal("Autre : reportée sur le devoir 2", Assert.Single(banc.Choix.Neutralisations).Motif);
    }

    [Fact]
    public async Task Une_cellule_non_notee_ne_se_neutralise_pas()
    {
        var banc = await BancNotes.CreerAsync(Enseignant);
        await ChoisirAsync(banc, banc.IdInterro);

        Assert.False(banc.Ligne(banc.Boubacar).PeutNeutraliser);
    }

    [Fact]
    public async Task Une_note_neutralisee_est_en_lecture_seule_ne_compte_pas_dans_le_resume_et_se_retablit()
    {
        var banc = await BancNotes.CreerAsync(Enseignant, preparer: b => b.Notes.Liste.Add(new NoteApiDto(Guid.NewGuid(), b.IdInterro, b.Zeinabou, 3m, false)));
        await ChoisirAsync(banc, banc.IdDevoir);
        await ChoisirAsync(banc, banc.IdInterro);
        Assert.Contains("Moyenne 5 / 10", banc.Vm.ResumeLigne); // (7 + 3) / 2

        var tache = banc.Ligne(banc.Zeinabou).NeutraliserCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<NeutraliserNoteViewModel>();
        modale.MotifIndex = modale.Motifs.ToList().IndexOf("Dispense");
        modale.ConfirmerCommand.Execute(null);
        await tache;

        Assert.Contains("Moyenne 7 / 10", banc.Vm.ResumeLigne);
        Assert.Contains("1 neutralisée", banc.Vm.ProgressionTexte);
        Assert.True(banc.Ligne(banc.Zeinabou).PeutRetablirNeutralisation);

        await banc.Ligne(banc.Zeinabou).RetablirNeutralisationCommand.ExecuteAsync(null);

        Assert.Equal([banc.NoteEnregistree(banc.IdInterro, banc.Zeinabou)!.Id], banc.Choix.NotesRetablies);
        Assert.False(banc.Ligne(banc.Zeinabou).EstNeutralisee);
        Assert.Contains("Moyenne 5 / 10", banc.Vm.ResumeLigne);
        Assert.Equal("La note de Zeinabou Moussa (3) compte de nouveau.", banc.Vm.MessageConfirmation);
    }

    [Fact]
    public async Task Une_panne_laisse_la_note_comptee_et_le_dit()
    {
        var banc = await BancNotes.CreerAsync(Enseignant);
        await ChoisirAsync(banc, banc.IdInterro);
        banc.Choix.Panne = new InvalidOperationException("SQLite error 5: 'database is locked'");

        var tache = banc.Ligne(banc.Aminata).NeutraliserCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<NeutraliserNoteViewModel>();
        modale.MotifIndex = modale.Motifs.ToList().IndexOf("Fraude");
        modale.ConfirmerCommand.Execute(null);
        await tache;

        Assert.Equal("La neutralisation n'a pas abouti ; la note compte toujours. Réessayez.", banc.Vm.MessageEchec);
        Assert.False(banc.Ligne(banc.Aminata).EstNeutralisee);
    }

    [Fact]
    public async Task Avant_le_verrouillage_l_enseignant_peut_neutraliser_apres_seule_la_direction()
    {
        var enseignant = await BancNotes.CreerAsync(Enseignant);
        await ChoisirAsync(enseignant, enseignant.IdDevoir);
        var ligneVerrouillee = enseignant.Ligne(enseignant.Aminata);
        Assert.False(ligneVerrouillee.PeutNeutraliser);
        await ligneVerrouillee.NeutraliserCommand.ExecuteAsync(null);
        Assert.Equal("Une fois l'évaluation verrouillée, seule la direction peut neutraliser une note.", enseignant.Vm.MessageEchec);
        Assert.Empty(enseignant.Choix.Neutralisations);

        var direction = await BancNotes.CreerAsync(Direction);
        await ChoisirAsync(direction, direction.IdDevoir);
        Assert.True(direction.Ligne(direction.Aminata).PeutNeutraliser);
    }

    [Fact]
    public async Task Sans_le_droit_de_modifier_une_note_rien_n_est_propose()
    {
        var banc = await BancNotes.CreerAsync([CodesPermission.NoteCreer]);
        await ChoisirAsync(banc, banc.IdInterro);

        Assert.False(banc.Ligne(banc.Aminata).PeutNeutraliser);
        Assert.False(banc.Vm.PeutAnnulerEvaluation);
    }

    [Fact]
    public async Task Neutraliser_avec_des_saisies_non_enregistrees_demande_d_abord_de_les_regler()
    {
        var banc = await BancNotes.CreerAsync(Enseignant);
        await ChoisirAsync(banc, banc.IdInterro);
        banc.Ligne(banc.Aminata).Texte = "9";

        var tache = banc.Ligne(banc.Aminata).NeutraliserCommand.ExecuteAsync(null);
        var choix = await ModalesDeTest.AttendreAsync<ModificationsNonEnregistreesViewModel>();
        choix.ResterCommand.Execute(null);
        await tache;

        Assert.Empty(banc.Choix.Neutralisations);
        Assert.Equal("9", banc.Ligne(banc.Aminata).Texte);
    }

    // =====================================================================================================
    // Annuler une évaluation
    // =====================================================================================================

    [Fact]
    public async Task Annuler_une_evaluation_demande_un_motif_puis_la_garde_visible_sans_effet_sur_la_saisie()
    {
        var banc = await BancNotes.CreerAsync(Enseignant);
        await ChoisirAsync(banc, banc.IdInterro);
        Assert.True(banc.Vm.PeutAnnulerEvaluation);

        var tache = banc.Vm.AnnulerEvaluationCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<AnnulerEvaluationViewModel>();
        modale.ConfirmerCommand.Execute(null);
        Assert.StartsWith("Le motif de l'annulation est obligatoire", modale.MotifErreur);
        modale.Motif = "  Sujet diffusé avant l'épreuve  ";
        modale.ConfirmerCommand.Execute(null);
        await tache;

        var (id, motif) = Assert.Single(banc.Choix.Annulations);
        Assert.Equal(banc.IdInterro, id);
        Assert.Equal("Sujet diffusé avant l'épreuve", motif);
        Assert.True(banc.Vm.EvaluationSelectionnee!.EstAnnulee);
        Assert.Equal("Annulée", banc.Vm.EvaluationSelectionnee.EtatLibelle);
        Assert.True(banc.Vm.EstEnLectureSeule);
        Assert.False(banc.Vm.AUneAction);
        Assert.False(banc.Vm.PeutModifierEvaluation);
        Assert.False(banc.Ligne(banc.Aminata).PeutNeutraliser);
        Assert.True(banc.Vm.PeutRetablirEvaluation);
        Assert.Equal("Cette évaluation est annulée (Sujet diffusé avant l'épreuve) : ni elle ni ses notes ne comptent plus dans les moyennes.", banc.Vm.InfoLectureSeule);
        Assert.Equal("Évaluation annulée : elle ne compte plus", banc.Vm.ProgressionTexte);
        Assert.Equal("« Interrogation » est annulée : ses notes ne comptent plus. Motif : Sujet diffusé avant l'épreuve.", banc.Vm.MessageConfirmation);
    }

    [Fact]
    public async Task Garder_l_evaluation_n_annule_rien()
    {
        var banc = await BancNotes.CreerAsync(Enseignant);
        await ChoisirAsync(banc, banc.IdInterro);

        var tache = banc.Vm.AnnulerEvaluationCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<AnnulerEvaluationViewModel>();
        modale.AnnulerCommand.Execute(null);
        await tache;

        Assert.Empty(banc.Choix.Annulations);
        Assert.False(banc.Vm.EvaluationSelectionnee!.EstAnnulee);
        Assert.Null(banc.Vm.MessageConfirmation);
    }

    [Fact]
    public async Task Une_evaluation_annulee_se_retablit_apres_confirmation()
    {
        var banc = await BancNotes.CreerAsync(Enseignant, preparer: b =>
        {
            var i = b.Evaluations.Liste.FindIndex(e => e.Id == b.IdInterro);
            b.Evaluations.Liste[i] = b.Evaluations.Liste[i] with { Annulee = true, MotifAnnulation = "Faite par erreur" };
        });
        await ChoisirAsync(banc, banc.IdInterro);
        Assert.True(banc.Vm.PeutRetablirEvaluation);

        var tache = banc.Vm.RetablirEvaluationCommand.ExecuteAsync(null);
        var confirmation = await ModalesDeTest.AttendreAsync<ConfirmationViewModel>();
        Assert.Equal("Rétablir l'évaluation ?", confirmation.Titre);
        confirmation.ConfirmerCommand.Execute(null);
        await tache;

        Assert.Equal([banc.IdInterro], banc.Choix.EvaluationsRetablies);
        Assert.False(banc.Vm.EvaluationSelectionnee!.EstAnnulee);
        Assert.Equal("« Interrogation » compte de nouveau : ses notes sont reprises dans les moyennes.", banc.Vm.MessageConfirmation);
    }

    [Fact]
    public async Task Une_evaluation_verrouillee_ne_s_annule_que_par_la_direction()
    {
        var enseignant = await BancNotes.CreerAsync(Enseignant);
        await ChoisirAsync(enseignant, enseignant.IdDevoir);
        Assert.False(enseignant.Vm.PeutAnnulerEvaluation);
        await enseignant.Vm.AnnulerEvaluationCommand.ExecuteAsync(null);
        Assert.Equal("Seule la direction peut annuler une évaluation soumise ou verrouillée.", enseignant.Vm.MessageEchec);

        var direction = await BancNotes.CreerAsync(Direction);
        await ChoisirAsync(direction, direction.IdDevoir);
        Assert.True(direction.Vm.PeutAnnulerEvaluation);
    }

    [Fact]
    public async Task Sur_une_evaluation_verrouillee_annuler_demande_le_mot_de_passe_et_renoncer_ne_change_rien()
    {
        var banc = await BancNotes.CreerAsync(Direction);
        await ChoisirAsync(banc, banc.IdDevoir);

        // Renoncer à la fenêtre du mot de passe : rien n'est annulé.
        var tache = banc.Vm.AnnulerEvaluationCommand.ExecuteAsync(null);
        var motif = await ModalesDeTest.AttendreAsync<AnnulerEvaluationViewModel>();
        motif.Motif = "Sujet diffusé avant l'épreuve";
        motif.ConfirmerCommand.Execute(null);
        var mdp = await ModalesDeTest.AttendreAsync<MotDePasseRequisViewModel>();
        Assert.False(mdp.PeutConfirmer); // champ vide
        mdp.AnnulerCommand.Execute(null);
        await tache;
        Assert.Empty(banc.Choix.Annulations);

        // Avec le mot de passe : il est transmis au service, qui le vérifie.
        tache = banc.Vm.AnnulerEvaluationCommand.ExecuteAsync(null);
        motif = await ModalesDeTest.AttendreAsync<AnnulerEvaluationViewModel>();
        motif.Motif = "Sujet diffusé avant l'épreuve";
        motif.ConfirmerCommand.Execute(null);
        mdp = await ModalesDeTest.AttendreAsync<MotDePasseRequisViewModel>();
        mdp.MotDePasse = "secret";
        await mdp.ConfirmerCommand.ExecuteAsync(null);
        await tache;
        Assert.Single(banc.Choix.Annulations);
        Assert.Equal("secret", Assert.Single(banc.Choix.MotsDePasse));
    }

    [Fact]
    public async Task Sur_une_evaluation_non_verrouillee_aucun_mot_de_passe_n_est_demande()
    {
        var banc = await BancNotes.CreerAsync(Enseignant);
        await ChoisirAsync(banc, banc.IdInterro);
        var tache = banc.Vm.AnnulerEvaluationCommand.ExecuteAsync(null);
        var motif = await ModalesDeTest.AttendreAsync<AnnulerEvaluationViewModel>();
        motif.Motif = "Faite par erreur";
        motif.ConfirmerCommand.Execute(null);
        await tache;
        Assert.Null(Assert.Single(banc.Choix.MotsDePasse));
    }

    [Fact]
    public async Task Un_mauvais_mot_de_passe_garde_la_fenetre_ouverte_et_ne_change_rien()
    {
        var modale = new MotDePasseRequisViewModel("Titre", "Consigne", "Direction", "Annuler l'évaluation",
            (_, _) => throw new GenieSoft.Domain.Exceptions.DomainException(GenieSoft.Client.Services.ServiceReouvertureEvaluationLocal.MessageMotDePasseIncorrect))
        { MotDePasse = "faux" };
        await modale.ConfirmerCommand.ExecuteAsync(null);
        Assert.Equal("Mot de passe incorrect : rien n'a été modifié.", modale.MessageErreur);
        Assert.Equal(string.Empty, modale.MotDePasse);
    }

    [Fact]
    public async Task Une_panne_laisse_l_evaluation_comptee_et_le_dit()
    {
        var banc = await BancNotes.CreerAsync(Enseignant);
        await ChoisirAsync(banc, banc.IdInterro);
        banc.Choix.Panne = new InvalidOperationException("disk I/O error");

        var tache = banc.Vm.AnnulerEvaluationCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<AnnulerEvaluationViewModel>();
        modale.Motif = "Faite par erreur";
        modale.ConfirmerCommand.Execute(null);
        await tache;

        Assert.Equal("L'annulation de « Interrogation » n'a pas abouti ; l'évaluation compte toujours. Réessayez.", banc.Vm.MessageEchec);
        Assert.False(banc.Vm.EvaluationSelectionnee!.EstAnnulee);
    }

    // =====================================================================================================
    // Vue d'ensemble : ce qui ne compte pas reste visible mais sort des moyennes
    // =====================================================================================================

    [Fact]
    public async Task La_vue_d_ensemble_barre_ce_qui_ne_compte_pas_et_l_exclut_des_moyennes()
    {
        var banc = await BancNotes.CreerAsync(Direction, preparer: b =>
        {
            var i = b.Notes.Liste.FindIndex(n => n.EvaluationId == b.IdDevoir && n.EleveId == b.Aminata);
            b.Notes.Liste[i] = b.Notes.Liste[i] with { Neutralisee = true, MotifNeutralisation = "Fraude" };
        });

        banc.Vm.AfficherVueEnsembleCommand.Execute(null);

        var aminata = banc.Vm.LignesVueEnsemble.Single(l => l.EleveId == banc.Aminata);
        var devoir = banc.Vm.Evaluations.ToList().FindIndex(e => e.Id == banc.IdDevoir);
        var interro = banc.Vm.Evaluations.ToList().FindIndex(e => e.Id == banc.IdInterro);
        Assert.True(aminata.Cellules[devoir].NeComptePas);
        Assert.Equal("10", aminata.Cellules[devoir].Texte);
        Assert.False(aminata.Cellules[interro].NeComptePas);
        // Officielle : « Devoir 1 » seule est verrouillée, et la note d'Aminata est neutralisée → aucune note comptée. Provisoire : Interrogation (7/10 = 14).
        Assert.Equal("—", aminata.MoyenneOfficielle);
        Assert.Equal("14", aminata.MoyenneProvisoire);
    }

    [Fact]
    public async Task Une_evaluation_annulee_sort_de_toutes_les_moyennes_de_la_vue_d_ensemble()
    {
        var banc = await BancNotes.CreerAsync(Direction, preparer: b =>
        {
            var i = b.Evaluations.Liste.FindIndex(e => e.Id == b.IdDevoir);
            b.Evaluations.Liste[i] = b.Evaluations.Liste[i] with { Annulee = true, MotifAnnulation = "Sujet diffusé" };
        });

        banc.Vm.AfficherVueEnsembleCommand.Execute(null);

        var boubacar = banc.Vm.LignesVueEnsemble.Single(l => l.EleveId == banc.Boubacar);
        Assert.Equal("—", boubacar.MoyenneOfficielle);
        Assert.Equal("—", boubacar.MoyenneProvisoire);
        Assert.Contains("1 annulée", banc.Vm.VueEnsembleRetenues);
        Assert.StartsWith("0 évaluation verrouillée sur 1 dans la moyenne officielle", banc.Vm.VueEnsembleRetenues);
    }
}
