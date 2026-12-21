using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.ViewModels.Notes;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Les briques de l'écran des notes prises une à une (RAPPORT.md §110) : le calcul des moyennes (même formule que le serveur), la ligne de saisie et ses trois états exclusifs, la puce d'évaluation,
/// les modales (messages, listes bornées) et la traduction de l'historique en phrases lisibles.</summary>
public class NotesBriquesTests
{
    // ----- Calcul des moyennes : la formule du serveur -----

    [Fact]
    public void La_moyenne_est_ponderee_par_le_coefficient_et_ramenee_sur_vingt()
    {
        // 10/20 (coef 1) et 16/20 (coef 2) : (10 + 32) / 3 = 14 — les chiffres du test du serveur.
        var moyenne = CalculsNotes.Moyenne([new ElementMoyenne(10m, false, 20m, 1m), new ElementMoyenne(16m, false, 20m, 2m)]);

        Assert.Equal(14m, moyenne);
    }

    [Fact]
    public void Une_note_sur_dix_est_normalisee_sur_vingt()
    {
        Assert.Equal(14m, CalculsNotes.Moyenne([new ElementMoyenne(7m, false, 10m, 1m)]));
    }

    [Fact]
    public void Une_absence_compte_zero_et_une_cellule_vide_est_exclue()
    {
        var avecAbsence = CalculsNotes.Moyenne([new ElementMoyenne(12m, false, 20m, 1m), new ElementMoyenne(null, true, 20m, 1m)]);
        var avecVide = CalculsNotes.Moyenne([new ElementMoyenne(12m, false, 20m, 1m), new ElementMoyenne(null, false, 20m, 1m)]);

        Assert.Equal(6m, avecAbsence);
        Assert.Equal(12m, avecVide);
    }

    [Fact]
    public void Sans_aucune_note_ni_absence_il_n_y_a_pas_de_moyenne_et_zero_n_est_pas_confondu_avec_rien()
    {
        Assert.Null(CalculsNotes.Moyenne([]));
        Assert.Null(CalculsNotes.Moyenne([new ElementMoyenne(null, false, 20m, 1m)]));
        Assert.Equal(0m, CalculsNotes.Moyenne([new ElementMoyenne(0m, false, 20m, 1m)]));
        Assert.Equal("—", CalculsNotes.FormaterMoyenne(null));
        Assert.Equal("0", CalculsNotes.FormaterMoyenne(0m));
    }

    [Fact]
    public void La_moyenne_est_arrondie_a_deux_decimales_loin_de_zero_et_affichee_a_la_francaise_sans_zero_inutile()
    {
        Assert.Equal(4.33m, CalculsNotes.Moyenne([new ElementMoyenne(13m, false, 20m, 1m), new ElementMoyenne(0m, false, 20m, 1m), new ElementMoyenne(0m, false, 20m, 1m)]));
        Assert.Equal("12,35", CalculsNotes.FormaterMoyenne(12.345m));
        Assert.Equal("12,4", CalculsNotes.FormaterMoyenne(12.4m));
        Assert.Equal("14", CalculsNotes.FormaterMoyenne(14.00m));
        Assert.Equal("1 note", CalculsNotes.Pluriel(1, "note", "notes"));
        Assert.Equal("3 notes", CalculsNotes.Pluriel(3, "note", "notes"));
    }

    // ----- Ligne de saisie -----

    private static NoteSaisieLigne Ligne(decimal? valeur = null, bool absent = false, bool existe = false, decimal bareme = 20m, bool lectureSeule = false) =>
        new(Guid.NewGuid(), "Aminata Souleymane", "AS", "NE-0001", bareme, lectureSeule, valeur, absent, existe);

    [Theory]
    [InlineData("14,5", 14.5)]
    [InlineData("14.5", 14.5)]
    [InlineData("  8 ", 8)]
    [InlineData("0", 0)]
    [InlineData("20", 20)]
    public void La_note_se_tape_avec_la_virgule_francaise_ou_le_point(string texte, double attendu)
    {
        var ligne = Ligne();

        ligne.Texte = texte;

        Assert.Null(ligne.Erreur);
        Assert.Equal((decimal)attendu, ligne.Valeur);
        Assert.True(ligne.EstNote);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("14,5,2")]
    [InlineData("1 2")]
    [InlineData("14 points")]
    public void Un_texte_qui_n_est_pas_un_nombre_est_signale_dans_un_message_clair(string texte)
    {
        var ligne = Ligne();

        ligne.Texte = texte;

        Assert.Equal("Saisissez un nombre (ex. 14,5).", ligne.Erreur);
        Assert.Null(ligne.Valeur);
        Assert.False(ligne.EstValide);
        Assert.True(ligne.EstModifiee); // une ligne en erreur n'est jamais ignorée : elle doit être corrigée
    }

    [Fact]
    public void Un_champ_vide_est_valide_c_est_non_note()
    {
        var ligne = Ligne(12m, existe: true);

        ligne.Texte = string.Empty;

        Assert.Null(ligne.Erreur);
        Assert.True(ligne.EstNonNote);
        Assert.True(ligne.EstModifiee);       // une note enregistrée a été retirée
        Assert.Equal("12", ligne.TexteInitial);
        Assert.Equal("Non noté", ligne.TexteActuel);
    }

    [Fact]
    public void La_ligne_se_lit_dans_l_etat_enregistre_et_n_est_pas_modifiee_tant_qu_on_n_y_touche_pas()
    {
        var note = Ligne(12.5m, existe: true);
        var absente = Ligne(null, absent: true, existe: true);
        var vide = Ligne();

        Assert.Equal("12,5", note.Texte);
        Assert.Equal("Absent · compte 0", absente.EtatLibelle);
        Assert.True(vide.EstNonNote);
        Assert.False(note.EstModifiee);
        Assert.False(absente.EstModifiee);
        Assert.False(vide.EstModifiee);
        Assert.Equal("Absent", absente.TexteInitial);
    }

    [Fact]
    public void Une_ancienne_note_a_la_fois_absente_et_chiffree_est_lue_comme_absente_ce_que_le_calcul_retient()
    {
        var ligne = Ligne(15m, absent: true, existe: true);

        Assert.True(ligne.EstAbsentAffiche);
        Assert.Equal(string.Empty, ligne.Texte);
        Assert.Null(ligne.Valeur);
        Assert.False(ligne.EstModifiee);
    }

    [Fact]
    public void Retablir_remet_l_etat_enregistre_et_MarquerCommeEnregistree_en_fait_le_nouvel_etat_de_reference()
    {
        var ligne = Ligne(12m, existe: true);
        ligne.Texte = "15";
        Assert.True(ligne.EstModifiee);

        ligne.Retablir();
        Assert.Equal("12", ligne.Texte);
        Assert.False(ligne.EstModifiee);

        ligne.Texte = "15";
        ligne.MarquerCommeEnregistree();
        Assert.False(ligne.EstModifiee);
        Assert.Equal("15", ligne.TexteInitial);
        Assert.True(ligne.ExisteEnBase);
    }

    [Fact]
    public void Une_ligne_en_lecture_seule_ignore_les_changements_de_statut()
    {
        var ligne = Ligne(12m, existe: true, lectureSeule: true);

        ligne.MarquerAbsentCommand.Execute(null);
        ligne.MarquerNonNoteCommand.Execute(null);

        Assert.False(ligne.EstEditable);
        Assert.Equal("12", ligne.Texte);
        Assert.False(ligne.EstAbsent);
    }

    [Fact]
    public void Le_bareme_borne_la_note_avec_son_propre_message_et_l_affiche_a_cote_du_champ()
    {
        var ligne = Ligne(bareme: 12.5m);

        ligne.Texte = "13";

        Assert.Equal("La note doit être comprise entre 0 et 12,5.", ligne.Erreur);
        Assert.Equal("12,5", ligne.BaremeAffiche);
    }

    // ----- Puce d'évaluation -----

    [Theory]
    [InlineData(StatutEvaluationApi.Brouillon, "Brouillon")]
    [InlineData(StatutEvaluationApi.Soumise, "À valider")]
    [InlineData(StatutEvaluationApi.Validee, "Verrouillée")]
    public void L_etat_d_une_evaluation_est_dit_en_mots(StatutEvaluationApi statut, string attendu)
    {
        var puce = new EvaluationPuce(new EvaluationApiDto(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "Devoir 1", new DateTime(2026, 9, 20), 20m, 1m, statut));

        Assert.Equal(attendu, puce.EtatLibelle);
        Assert.Equal(statut == StatutEvaluationApi.Validee, puce.EstVerrouillee);
        Assert.Equal(statut == StatutEvaluationApi.Soumise, puce.EstAValider);
        Assert.Equal(statut == StatutEvaluationApi.Brouillon, puce.EstBrouillon);
    }

    [Fact]
    public void Une_puce_dit_son_bareme_son_coefficient_et_sa_date_et_garde_les_valeurs_par_defaut_quand_elles_manquent()
    {
        var complete = new EvaluationPuce(new EvaluationApiDto(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "Composition", new DateTime(2026, 10, 14), 12.5m, 2m, StatutEvaluationApi.Brouillon));
        var sansValeurs = new EvaluationPuce(new EvaluationApiDto(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "Devoir", new DateTime(2026, 10, 14), null, null, StatutEvaluationApi.Brouillon));

        Assert.Equal("sur 12,5 · poids 2", complete.Detail);
        Assert.Equal("14/10/2026", complete.DateAffichee);
        Assert.Equal("Composition, sur 12,5 · poids 2, 14/10/2026, Brouillon", complete.Description);
        Assert.Equal("sur 20 · poids 1", sansValeurs.Detail); // même défaut que le calcul des moyennes
    }

    // ----- Modales -----

    [Fact]
    public void La_modale_des_modifications_non_enregistrees_accorde_son_message_et_porte_les_trois_issues()
    {
        var une = new ModificationsNonEnregistreesViewModel(1, "Devoir 1");
        var plusieurs = new ModificationsNonEnregistreesViewModel(4, "Devoir 1");

        Assert.Equal("1 note de « Devoir 1 » n'est pas enregistrée. Que voulez-vous faire ?", une.Message);
        Assert.Equal("4 notes de « Devoir 1 » ne sont pas enregistrées. Que voulez-vous faire ?", plusieurs.Message);

        ChoixModifications? choix = null;
        une.Rattacher(c => choix = c);
        une.AbandonnerCommand.Execute(null);
        Assert.Equal(ChoixModifications.Abandonner, choix);
    }

    [Theory]
    [InlineData(1, null, "1 note déjà enregistrée pour « Devoir 1 » va être modifiée. L'ancienne valeur reste consultable dans l'historique.")]
    [InlineData(10, null, "10 notes déjà enregistrées pour « Devoir 1 » vont être modifiées. Les anciennes valeurs restent consultables dans l'historique.")]
    [InlineData(11, "et 1 autre modification", null)]
    [InlineData(14, "et 4 autres modifications", null)]
    public void La_modale_avant_apres_borne_sa_liste_a_dix_lignes_puis_resume_le_reste(int nombre, string? autres, string? consigne)
    {
        var changements = Enumerable.Range(1, nombre).Select(i => new ChangementNote($"Élève {i}", "10", "11")).ToList();

        var modale = new ConfirmerModificationsNotesViewModel("Devoir 1", changements);

        Assert.Equal(Math.Min(nombre, 10), modale.Changements.Count);
        Assert.Equal(autres, modale.Autres);
        Assert.Equal(autres is not null, modale.ADesAutres);
        if (consigne is not null)
        {
            Assert.Equal(consigne, modale.Consigne);
        }

        Assert.Equal("Modifier des notes déjà enregistrées ?", modale.Titre);
    }

    [Theory]
    [InlineData(ModeVerrouillage.Verrouiller, "Verrouiller « Devoir 1 » ?", "Verrouiller", "Après verrouillage, ces notes comptent dans les moyennes officielles. Pour corriger ensuite, il faudra la rouvrir avec un mot de passe et un motif.")]
    [InlineData(ModeVerrouillage.Soumettre, "Soumettre « Devoir 1 » à validation ?", "Soumettre", "L'évaluation sera transmise à la direction pour validation. Elle reste modifiable tant qu'elle n'est pas validée.")]
    [InlineData(ModeVerrouillage.Valider, "Valider « Devoir 1 » ?", "Valider", "Après validation, ces notes comptent dans les moyennes officielles. Pour corriger ensuite, il faudra la rouvrir avec un mot de passe et un motif.")]
    public void La_modale_de_verrouillage_a_son_titre_son_bouton_et_sa_consigne_selon_l_action(ModeVerrouillage mode, string titre, string bouton, string consigne)
    {
        var modale = new VerrouillerEvaluationViewModel(mode, "Devoir 1", ["2 notes saisies"], [], _ => Task.CompletedTask) { NotesVerifiees = true };

        Assert.Equal(titre, modale.Titre);
        Assert.Equal(bouton, modale.TexteConfirmer);
        Assert.Equal(consigne, modale.Consigne);
        Assert.False(modale.AvertissementsPresents);
    }

    [Fact]
    public async Task La_modale_de_verrouillage_montre_le_message_du_domaine_tel_quel_et_un_message_propre_pour_toute_autre_panne()
    {
        var domaine = new VerrouillerEvaluationViewModel(ModeVerrouillage.Verrouiller, "Devoir 1", [], [], _ => throw new DomainException("Vous n'avez pas le droit de valider une évaluation. Demandez à un administrateur de le faire.")) { NotesVerifiees = true };
        await domaine.ConfirmerCommand.ExecuteAsync(null);
        Assert.Equal("Vous n'avez pas le droit de valider une évaluation. Demandez à un administrateur de le faire.", domaine.MessageErreur);

        var api = new VerrouillerEvaluationViewModel(ModeVerrouillage.Valider, "Devoir 1", [], [], _ => throw new AppelApiEchoueException("Seule une évaluation soumise peut être validée.")) { NotesVerifiees = true };
        await api.ConfirmerCommand.ExecuteAsync(null);
        Assert.Equal("Seule une évaluation soumise peut être validée.", api.MessageErreur);

        var technique = new VerrouillerEvaluationViewModel(ModeVerrouillage.Soumettre, "Devoir 1", [], [], _ => throw new InvalidOperationException("SQLite Error 5")) { NotesVerifiees = true };
        await technique.ConfirmerCommand.ExecuteAsync(null);
        Assert.Equal("La soumission de « Devoir 1 » n'a pas abouti. L'évaluation reste modifiable. Réessayez.", technique.MessageErreur);
        Assert.False(technique.EstEnCours);
    }

    [Fact]
    public async Task Verrouiller_exige_la_case_j_ai_verifie_mais_pas_soumettre()
    {
        var appels = 0;
        var modale = new VerrouillerEvaluationViewModel(ModeVerrouillage.Verrouiller, "Devoir 1", [], ["1 élève n'a pas de note"], _ => { appels++; return Task.CompletedTask; });
        Assert.False(modale.PeutConfirmer);
        Assert.Contains("resteront sans note", modale.TexteVerification);
        await modale.ConfirmerCommand.ExecuteAsync(null);
        Assert.Equal(0, appels);

        modale.NotesVerifiees = true;
        await modale.ConfirmerCommand.ExecuteAsync(null);
        Assert.Equal(1, appels);

        Assert.True(new VerrouillerEvaluationViewModel(ModeVerrouillage.Soumettre, "Devoir 1", [], [], _ => Task.CompletedTask).PeutConfirmer);
    }

    [Fact]
    public async Task Rouvrir_exige_motif_et_mot_de_passe_et_garde_la_fenetre_ouverte_sur_un_refus()
    {
        string? recu = null;
        var modale = new RouvrirEvaluationViewModel("Devoir 1", "Mariama Issa", 2, (mdp, motif, _) =>
        {
            if (mdp != "bon") throw new DomainException(ServiceReouvertureEvaluationLocal.MessageMotDePasseIncorrect);
            recu = motif;
            return Task.CompletedTask;
        });
        Assert.Contains("2 bulletins", modale.AvertissementBulletins);
        Assert.False(modale.PeutConfirmer);

        modale.Motif = "court";
        modale.MotDePasse = "faux";
        Assert.NotNull(modale.ErreurMotif);
        Assert.False(modale.PeutConfirmer);

        modale.Motif = "Moussa : 8 saisi au lieu de 18";
        Assert.True(modale.PeutConfirmer);
        await modale.ConfirmerCommand.ExecuteAsync(null);
        Assert.Equal(ServiceReouvertureEvaluationLocal.MessageMotDePasseIncorrect, modale.MessageErreur);
        Assert.Equal(string.Empty, modale.MotDePasse); // vidé après un refus
        Assert.Null(recu);

        modale.MotDePasse = "bon";
        await modale.ConfirmerCommand.ExecuteAsync(null);
        Assert.Equal("Moussa : 8 saisi au lieu de 18", recu);
    }

    // ----- Historique lisible -----

    [Fact]
    public void Un_code_d_action_inconnu_ne_casse_pas_l_historique_il_reste_lisible()
    {
        var entree = new EntreeHistoriqueNote(Guid.NewGuid(), Guid.NewGuid(), "reouverture", 8m, 9m, "Correction d'une erreur de saisie", Guid.NewGuid(), "Mariama Issa", new DateTime(2026, 10, 15, 8, 30, 0, DateTimeKind.Utc));

        var ligne = LigneHistorique.Depuis(entree, "Aminata Souleymane");

        Assert.Equal("Modification", ligne.Action);
        Assert.Equal("8 → 9", ligne.Changement);
        Assert.True(ligne.AUnMotif);
        Assert.Equal("Correction d'une erreur de saisie", ligne.Motif);
        Assert.Matches(@"^\d{2}/\d{2}/\d{4} \d{2}:\d{2}$", ligne.Quand);
    }

    [Fact]
    public void Un_ancien_absent_devenu_note_s_ecrit_Absent_vers_la_valeur()
    {
        var entree = new EntreeHistoriqueNote(Guid.NewGuid(), Guid.NewGuid(), ActionsJournalNotes.Modification, null, 9m, null, Guid.NewGuid(), "Mariama Issa", DateTime.UtcNow);

        Assert.Equal("Absent → 9", LigneHistorique.Depuis(entree, null).Changement);
        Assert.False(LigneHistorique.Depuis(entree, null).AUnMotif);
    }

    // ----- Divers -----

    [Fact]
    public void Le_contexte_memorise_est_remis_a_zero_a_la_demande()
    {
        var utilisateur = Guid.NewGuid();
        ContexteSaisieNotes.Memoriser(utilisateur, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null);
        Assert.Equal(utilisateur, ContexteSaisieNotes.Dernier!.UtilisateurId);

        ContexteSaisieNotes.Reinitialiser();

        Assert.Null(ContexteSaisieNotes.Dernier);
    }

    [Theory]
    [InlineData("Non généré", true, false, false, false)]
    [InlineData("Générés", false, true, false, false)]
    [InlineData("Partiellement publiés", false, false, true, false)]
    [InlineData("Publiés", false, false, false, true)]
    public void Le_statut_d_une_classe_de_bulletins_porte_ses_indicateurs_de_couleur(string statut, bool nonGenere, bool genere, bool partiel, bool publie)
    {
        var ligne = new ClasseBulletinLigne(Guid.NewGuid(), "6ème A", 28, 28, "12", statut);

        Assert.Equal((nonGenere, genere, partiel, publie), (ligne.EstNonGenere, ligne.EstGenere, ligne.EstPartiellementPublie, ligne.EstPublie));
    }

    [Theory]
    [InlineData(0, 0, 0, false, false)] // classe vide : rien à générer, rien à voir
    [InlineData(0, 0, 1, false, true)]  // élève passé ailleurs : son bulletin reste visible
    [InlineData(3, 0, 0, true, false)]
    [InlineData(3, 3, 0, false, true)]
    public void Une_classe_sans_eleve_n_offre_pas_Generer_et_garde_Voir_pour_les_eleves_partis(int effectif, int bulletins, int partis, bool generer, bool voir)
    {
        var ligne = new ClasseBulletinLigne(Guid.NewGuid(), "3ème A", effectif, bulletins, "—", "Non généré", NombreElevesPartis: partis);

        Assert.Equal((generer, voir), (ligne.AfficherGenerer, ligne.AVoir));
    }

    [Fact]
    public void Un_eleve_passe_dans_une_autre_classe_est_signale_dans_la_liste_des_bulletins()
    {
        var eleveId = Guid.NewGuid();
        var eleves = new Dictionary<Guid, EleveApiDto> { [eleveId] = new(eleveId, "M-1", "Awa", "Diallo", Guid.NewGuid(), true, null, null, null) };
        var bulletin = new BulletinApiDto(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), eleveId, Guid.NewGuid(), 1, StatutBulletinApi.Genere, [], null);

        var vm = new ClasseBulletinsApercuViewModel("3ème A", [bulletin], eleves, new Dictionary<Guid, string> { [eleveId] = "3 ème D" });

        Assert.Equal("Awa Diallo (passé en 3 ème D)", Assert.Single(vm.Lignes).Nom);
    }
}
