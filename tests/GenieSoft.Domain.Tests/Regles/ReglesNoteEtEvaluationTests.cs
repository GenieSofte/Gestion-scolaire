using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Domain.Tests.Regles;

/// <summary>Règles d'une note et d'une évaluation (RAPPORT.md §110, lot 1D) : une seule définition pour la saisie, le service local hors ligne et les handlers serveur.</summary>
public class ReglesNoteEtEvaluationTests
{
    // ----- Valeur d'une note -----

    [Theory]
    [InlineData("0", 20)]
    [InlineData("20", 20)]
    [InlineData("12.5", 20)]
    [InlineData("7.25", 10)]
    public void Une_note_dans_le_bareme_est_acceptee(string texte, int bareme)
    {
        Assert.True(ReglesNote.Valider(decimal.Parse(texte, System.Globalization.CultureInfo.InvariantCulture), false, bareme).EstValide);
    }

    [Theory]
    [InlineData("-0.5", 20, "La note doit être comprise entre 0 et 20.")]
    [InlineData("150", 20, "La note doit être comprise entre 0 et 20.")]
    [InlineData("10.5", 10, "La note doit être comprise entre 0 et 10.")]
    public void Une_note_hors_bareme_est_refusee_avec_le_bareme_dans_le_message(string texte, int bareme, string attendu)
    {
        Assert.Equal(attendu, ReglesNote.Valider(decimal.Parse(texte, System.Globalization.CultureInfo.InvariantCulture), false, bareme).Erreur(ReglesNote.ChampValeur));
    }

    [Fact]
    public void Le_message_montre_un_bareme_decimal_a_la_francaise()
    {
        Assert.Equal("La note doit être comprise entre 0 et 12,5.", ReglesNote.Valider(13m, false, 12.5m).Erreur(ReglesNote.ChampValeur));
    }

    [Fact]
    public void Une_note_a_trois_decimales_est_refusee()
    {
        Assert.Equal("La note ne peut avoir que deux décimales au maximum.", ReglesNote.Valider(12.345m, false, 20m).Erreur(ReglesNote.ChampValeur));
    }

    [Fact]
    public void Sans_bareme_la_note_est_bornee_a_vingt()
    {
        Assert.True(ReglesNote.Valider(20m, false, null).EstValide);
        Assert.False(ReglesNote.Valider(21m, false, null).EstValide);
    }

    [Fact]
    public void Un_eleve_absent_ne_peut_pas_avoir_de_note()
    {
        Assert.Equal(
            "Un élève absent ne peut pas avoir de note : choisissez « Noté » ou « Absent », pas les deux.",
            ReglesNote.Valider(15m, true, 20m).Erreur(ReglesNote.ChampValeur));
    }

    [Fact]
    public void Absent_sans_valeur_et_non_note_sont_valides()
    {
        Assert.True(ReglesNote.Valider(null, true, 20m).EstValide);
        Assert.True(ReglesNote.Valider(null, false, 20m).EstValide);
    }

    [Theory]
    [InlineData(null, false, EtatNote.NonNote)]
    [InlineData(null, true, EtatNote.Absent)]
    [InlineData(14, false, EtatNote.Note)]
    [InlineData(0, false, EtatNote.Note)]
    public void L_etat_d_une_note_distingue_zero_de_non_note(int? valeur, bool absent, EtatNote attendu)
    {
        Assert.Equal(attendu, ReglesNote.Etat(valeur, absent));
    }

    [Fact]
    public void Une_evaluation_validee_refuse_la_saisie_avec_le_nom_de_l_evaluation()
    {
        Assert.Equal("L'évaluation « Devoir 1 » est verrouillée : ses notes ne peuvent plus être modifiées.",
            ReglesNote.ErreurEvaluationModifiable(StatutEvaluation.Validee, "Devoir 1"));
        Assert.Null(ReglesNote.ErreurEvaluationModifiable(StatutEvaluation.Brouillon, "Devoir 1"));
        Assert.Null(ReglesNote.ErreurEvaluationModifiable(StatutEvaluation.Soumise, "Devoir 1"));
    }

    // ----- Action du journal : rien d'inutile n'est consigné -----

    [Fact]
    public void Une_cellule_restee_vide_ne_laisse_aucune_trace()
    {
        Assert.Null(ReglesNote.ActionJournal(existait: false, null, false, null, false));
    }

    [Fact]
    public void Une_valeur_inchangee_ne_laisse_aucune_trace()
    {
        Assert.Null(ReglesNote.ActionJournal(true, 12m, false, 12.00m, false));
        Assert.Null(ReglesNote.ActionJournal(true, null, true, null, true));
        Assert.Null(ReglesNote.ActionJournal(true, null, false, null, false));
    }

    [Theory]
    [InlineData(false, null, false, 12, false, ActionsJournalNotes.Creation)]
    [InlineData(false, null, false, null, true, ActionsJournalNotes.Absence)]
    [InlineData(true, 12, false, 15, false, ActionsJournalNotes.Modification)]
    [InlineData(true, 12, false, null, true, ActionsJournalNotes.Absence)]
    [InlineData(true, 12, false, null, false, ActionsJournalNotes.Retrait)]
    [InlineData(true, null, true, null, false, ActionsJournalNotes.Retrait)]
    [InlineData(true, null, true, 9, false, ActionsJournalNotes.Modification)]
    [InlineData(true, null, false, 9, false, ActionsJournalNotes.Creation)]
    public void L_action_du_journal_dit_ce_qui_s_est_passe(bool existait, int? ancienne, bool ancienAbsent, int? nouvelle, bool nouvelAbsent, string attendu)
    {
        Assert.Equal(attendu, ReglesNote.ActionJournal(existait, ancienne, ancienAbsent, nouvelle, nouvelAbsent));
    }

    // ----- L'entité refuse aussi l'état contradictoire, quelle que soit la voie d'écriture -----

    [Fact]
    public void Une_note_ne_peut_etre_creee_absente_avec_une_valeur()
    {
        Assert.Throws<DomainException>(() => new Note(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), valeur: 15m, absent: true));
    }

    [Fact]
    public void Une_note_ne_peut_etre_modifiee_en_absente_avec_une_valeur()
    {
        var note = new Note(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), valeur: 12m);

        Assert.Throws<DomainException>(() => note.Modifier(15m, true, Guid.NewGuid(), DateTime.UtcNow));
        Assert.Equal(12m, note.Valeur);
        Assert.False(note.Absent);
    }

    // ----- Évaluation -----

    private static readonly DateTime Debut = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Fin = new(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Une_evaluation_complete_dans_la_periode_est_valide()
    {
        Assert.True(ReglesEvaluation.Valider("Devoir n°1", 20m, 1m, new DateTime(2026, 10, 14), Debut, Fin).EstValide);
    }

    [Fact]
    public void Les_bornes_de_la_periode_sont_incluses()
    {
        Assert.True(ReglesEvaluation.Valider("Devoir", 20m, 1m, new DateTime(2026, 9, 1), Debut, Fin).EstValide);
        Assert.True(ReglesEvaluation.Valider("Devoir", 20m, 1m, new DateTime(2026, 12, 15, 15, 30, 0), Debut, Fin).EstValide);
    }

    [Fact]
    public void Une_date_hors_periode_est_refusee_avec_les_bornes()
    {
        var resultat = ReglesEvaluation.Valider("Devoir", 20m, 1m, new DateTime(2026, 12, 16), Debut, Fin);

        Assert.Equal("La date doit être comprise entre le 01/09/2026 et le 15/12/2026.", resultat.Erreur(ReglesEvaluation.ChampDate));
    }

    [Fact]
    public void Sans_bornes_de_periode_la_date_n_est_pas_comparee()
    {
        Assert.True(ReglesEvaluation.Valider("Devoir", 20m, 1m, new DateTime(2030, 1, 1), null, null).EstValide);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("    ")]
    public void Un_nom_vide_est_refuse(string? nom)
    {
        Assert.NotNull(ReglesEvaluation.Valider(nom, 20m, 1m, Debut, Debut, Fin).Erreur(ReglesEvaluation.ChampNom));
    }

    [Fact]
    public void Un_nom_de_plus_de_150_caracteres_est_refuse()
    {
        Assert.Equal("Le nom ne peut pas dépasser 150 caractères.",
            ReglesEvaluation.Valider(new string('a', 151), 20m, 1m, Debut, Debut, Fin).Erreur(ReglesEvaluation.ChampNom));
        Assert.True(ReglesEvaluation.Valider(new string('a', 150), 20m, 1m, Debut, Debut, Fin).EstValide);
    }

    [Theory]
    [InlineData(null, "Le barème est obligatoire (ex. 20).")]
    [InlineData(0, "Le barème doit être supérieur à 0 et ne peut pas dépasser 999,99.")]
    [InlineData(-5, "Le barème doit être supérieur à 0 et ne peut pas dépasser 999,99.")]
    [InlineData(1000, "Le barème doit être supérieur à 0 et ne peut pas dépasser 999,99.")]
    public void Un_bareme_invalide_est_refuse(int? bareme, string attendu)
    {
        Assert.Equal(attendu, ReglesEvaluation.Valider("Devoir", bareme, 1m, Debut, Debut, Fin).Erreur(ReglesEvaluation.ChampNoteMaximale));
    }

    [Theory]
    [InlineData(null, "Le coefficient est obligatoire (ex. 1).")]
    [InlineData(0, "Le coefficient doit être supérieur à 0 et ne peut pas dépasser 999,99.")]
    [InlineData(-1, "Le coefficient doit être supérieur à 0 et ne peut pas dépasser 999,99.")]
    public void Un_coefficient_invalide_est_refuse(int? coefficient, string attendu)
    {
        Assert.Equal(attendu, ReglesEvaluation.Valider("Devoir", 20m, coefficient, Debut, Debut, Fin).Erreur(ReglesEvaluation.ChampCoefficient));
    }

    [Fact]
    public void Une_date_absente_est_refusee()
    {
        Assert.Equal("La date de l'évaluation est obligatoire.", ReglesEvaluation.Valider("Devoir", 20m, 1m, null, Debut, Fin).Erreur(ReglesEvaluation.ChampDate));
    }

    [Fact]
    public void Plusieurs_erreurs_sont_rapportees_champ_par_champ()
    {
        var resultat = ReglesEvaluation.Valider("", 0m, 0m, null, Debut, Fin);

        Assert.Equal(4, resultat.Erreurs.Count);
    }
}
