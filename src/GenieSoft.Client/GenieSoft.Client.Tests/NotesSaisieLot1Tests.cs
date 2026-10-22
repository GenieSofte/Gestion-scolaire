using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Notes;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.Views.Notes;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Saisie des notes, lot 1 du RAPPORT.md §114 : progression de chaque évaluation (S6), tableau numéroté à fond alterné (S9),
/// « a » / « n » au clavier (S10), résumé toujours visible dans la barre épinglée (S12), « Verrouiller » désactivé avec sa raison (S13),
/// « Modifier l'évaluation » branché (S8). Chaque message est asserté mot pour mot.</summary>
[Collection("État applicatif statique séquentiel")]
public class NotesSaisieLot1Tests : IDisposable
{
    private static readonly string[] TousAvecModification = [.. BancNotes.Tous, CodesPermission.EvaluationModifier];

    public NotesSaisieLot1Tests() => Nettoyer();

    public void Dispose() => Nettoyer();

    private static void Nettoyer()
    {
        ServiceModal.Instance.ModalActif = null;
        SessionUtilisateur.Fermer();
        ContexteSaisieNotes.Reinitialiser();
    }

    [Fact]
    public async Task Chaque_evaluation_dit_sa_progression_et_elle_suit_la_saisie()
    {
        var banc = await BancNotes.CreerAsync();

        Assert.Equal("2/3 saisies", banc.Vm.Evaluations.Single(e => e.Id == banc.IdDevoir).Progression);
        var interro = banc.Vm.Evaluations.Single(e => e.Id == banc.IdInterro);
        Assert.Equal("1/3 saisie", interro.Progression);

        banc.Ligne(banc.Boubacar).Texte = "8";

        Assert.Equal("2/3 saisies", interro.Progression);
    }

    [Fact]
    public async Task Les_lignes_sont_numerotees_avec_un_fond_alterne()
    {
        var banc = await BancNotes.CreerAsync();

        Assert.Equal([1, 2, 3], banc.Vm.Lignes.Select(l => l.Numero).ToArray());
        Assert.Equal([false, true, false], banc.Vm.Lignes.Select(l => l.EstLignePaire).ToArray());
    }

    [Fact]
    public async Task Le_champ_dit_l_etat_et_l_etat_n_est_ecrit_que_s_il_ne_s_y_lit_pas()
    {
        var banc = await BancNotes.CreerAsync();
        var ligne = banc.Ligne(banc.Boubacar);

        Assert.True(ligne.EtatAAfficher);              // non noté
        ligne.Texte = "8";
        Assert.False(ligne.EtatAAfficher);             // « Noté » se lit dans le champ
        ligne.MarquerAbsentCommand.Execute(null);
        Assert.Equal("abs", ligne.Indication);
        Assert.True(ligne.EtatAAfficher);
    }

    [Fact]
    public async Task Verrouiller_est_desactive_avec_sa_raison_tant_que_des_notes_sont_en_erreur_ou_non_enregistrees()
    {
        var banc = await BancNotes.CreerAsync();

        Assert.Null(banc.Vm.RaisonActionImpossible);
        Assert.True(banc.Vm.PeutLancerAction);

        banc.Ligne(banc.Boubacar).Texte = "21";
        Assert.Equal("Pour verrouiller, corrigez d'abord les notes signalées en rouge.", banc.Vm.RaisonActionImpossible);
        Assert.False(banc.Vm.PeutLancerAction);

        banc.Ligne(banc.Boubacar).Texte = "8";
        Assert.Equal("Pour verrouiller, enregistrez d'abord vos modifications.", banc.Vm.RaisonActionImpossible);

        await banc.Vm.EnregistrerCommand.ExecuteAsync(null);
        Assert.Null(banc.Vm.RaisonActionImpossible);
        Assert.True(banc.Vm.PeutLancerAction);
    }

    [Fact]
    public async Task L_enseignant_lit_la_raison_avec_son_propre_verbe()
    {
        var banc = await BancNotes.CreerAsync(BancNotes.Enseignant);

        banc.Ligne(banc.Boubacar).Texte = "8";

        Assert.Equal("Pour soumettre, enregistrez d'abord vos modifications.", banc.Vm.RaisonActionImpossible);
    }

    [Fact]
    public async Task Le_resume_reste_visible_dans_la_barre_meme_en_lecture_seule()
    {
        var banc = await BancNotes.CreerAsync(BancNotes.Lecture);

        Assert.True(banc.Vm.BarreVisible);
        Assert.False(banc.Vm.BarreActionsVisible);
        Assert.Equal("Moyenne 7 / 10 · Meilleure 7 / 10 · Plus faible 7 / 10 · Réussite 100 %", banc.Vm.ResumeLigne);
    }

    [Fact]
    public async Task Modifier_l_evaluation_preremplit_la_modale_enregistre_et_le_dit()
    {
        var banc = await BancNotes.CreerAsync(TousAvecModification);
        Assert.True(banc.Vm.PeutModifierEvaluation);

        var tache = banc.Vm.ModifierEvaluationCommand.ExecuteAsync(null);
        var modale = await ModalesDeTest.AttendreAsync<NouvelleEvaluationViewModel>();

        Assert.True(modale.EstModification);
        Assert.False(modale.TypeModifiable);
        Assert.Equal("Modifier l'évaluation", modale.Titre);
        Assert.Equal("Enregistrer les modifications", modale.LibelleValider);
        Assert.Equal("Interrogation", modale.Nom);
        Assert.Equal(10m, modale.NoteMaximale);
        Assert.Equal(new DateTime(2026, 10, 10), modale.DateEvaluation!.Value.Date);

        modale.Nom = "Interrogation 1";
        await modale.CreerCommand.ExecuteAsync(null);
        await tache;

        var (id, requete) = Assert.Single(banc.Evaluations.Modifications);
        Assert.Equal(banc.IdInterro, id);
        Assert.Equal("Interrogation 1", requete.Nom);
        Assert.Equal("L'évaluation « Interrogation 1 » a été modifiée.", banc.Vm.MessageConfirmation);
        Assert.Equal("Interrogation 1", banc.Vm.EvaluationSelectionnee!.Nom);
        Assert.Empty(banc.Evaluations.Creations);
    }

    [Fact]
    public async Task Une_evaluation_verrouillee_ou_sans_droit_ne_se_modifie_pas_et_le_message_le_dit()
    {
        var banc = await BancNotes.CreerAsync(TousAvecModification);
        await banc.Vm.SelectionnerEvaluationCommand.ExecuteAsync(banc.Vm.Evaluations.Single(e => e.Id == banc.IdDevoir));

        Assert.False(banc.Vm.PeutModifierEvaluation);
        await banc.Vm.ModifierEvaluationCommand.ExecuteAsync(null);
        Assert.Null(ServiceModal.Instance.ModalActif);
        Assert.Equal("« Devoir 1 » est verrouillée : elle ne peut plus être modifiée.", banc.Vm.MessageEchec);

        var sansDroit = await BancNotes.CreerAsync();
        await sansDroit.Vm.ModifierEvaluationCommand.ExecuteAsync(null);
        Assert.Null(ServiceModal.Instance.ModalActif);
        Assert.Equal("Vous n'avez pas le droit de modifier une évaluation. Demandez à un administrateur de le faire.", sansDroit.Vm.MessageEchec);
        Assert.Empty(sansDroit.Evaluations.Modifications);
    }

    [AvaloniaFact]
    public async Task Taper_a_ou_n_dans_un_champ_de_note_marque_absent_ou_non_note_sans_ecrire_la_lettre()
    {
        var banc = await BancNotes.CreerAsync();
        var vue = new NotesView { DataContext = banc.Vm };
        var fenetre = new Window { Width = 1366, Height = 900, Content = vue };
        fenetre.Show();
        Dispatcher.UIThread.RunJobs();

        var champs = vue.GetVisualDescendants().OfType<TextBox>().Where(t => t.Classes.Contains("champ-note")).ToList();
        var champ = champs.First(t => ReferenceEquals(t.DataContext, banc.Ligne(banc.Aminata)));
        champ.Focus();

        champ.RaiseEvent(new TextInputEventArgs { RoutedEvent = InputElement.TextInputEvent, Text = "a", Source = champ });
        Assert.True(banc.Ligne(banc.Aminata).EstAbsent);
        Assert.Equal(string.Empty, banc.Ligne(banc.Aminata).Texte);

        champ.RaiseEvent(new TextInputEventArgs { RoutedEvent = InputElement.TextInputEvent, Text = "n", Source = champ });
        Assert.Equal(EtatNote.NonNote, banc.Ligne(banc.Aminata).Etat);
        Assert.Equal(string.Empty, banc.Ligne(banc.Aminata).Texte);

        fenetre.Close();
    }
}
