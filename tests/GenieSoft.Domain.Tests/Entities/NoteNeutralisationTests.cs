using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

/// <summary>Neutraliser une note (RAPPORT.md §120) : elle reste visible mais ne compte plus. Jamais de suppression, un motif obligatoire,
/// réversible, et une note neutralisée ne se modifie pas tant qu'elle n'est pas rétablie.</summary>
public class NoteNeutralisationTests
{
    private static readonly Guid Auteur = Guid.NewGuid();
    private static readonly DateTime Maintenant = new(2026, 10, 22, 9, 30, 0, DateTimeKind.Utc);

    private static Note NoteDe(decimal? valeur = 12m, bool absent = false) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), absent ? null : valeur, absent);

    [Fact]
    public void Une_note_n_est_pas_neutralisee_a_sa_creation()
    {
        var note = NoteDe();

        Assert.False(note.Neutralisee);
        Assert.Null(note.MotifNeutralisation);
        Assert.Null(note.NeutraliseePar);
        Assert.Null(note.DateNeutralisation);
    }

    [Fact]
    public void Neutraliser_garde_la_valeur_et_enregistre_motif_auteur_et_date()
    {
        var note = NoteDe(12m);

        note.Neutraliser("  Fraude  ", Auteur, Maintenant);

        Assert.True(note.Neutralisee);
        Assert.Equal(12m, note.Valeur);
        Assert.Equal("Fraude", note.MotifNeutralisation);
        Assert.Equal(Auteur, note.NeutraliseePar);
        Assert.Equal(Maintenant, note.DateNeutralisation);
        Assert.Equal(Auteur, note.ModifiePar);
        Assert.Equal(Maintenant, note.DateModification);
    }

    [Fact]
    public void Une_absence_peut_etre_neutralisee()
    {
        var note = NoteDe(absent: true);

        note.Neutraliser("Absence justifiée", Auteur, Maintenant);

        Assert.True(note.Neutralisee);
        Assert.True(note.Absent);
    }

    [Fact]
    public void Une_cellule_non_notee_n_a_rien_a_neutraliser()
    {
        var note = NoteDe(valeur: null);

        var erreur = Assert.Throws<DomainException>(() => note.Neutraliser("Dispense", Auteur, Maintenant));

        Assert.Contains("il n'y a rien à neutraliser", erreur.Message);
        Assert.False(note.Neutralisee);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Le_motif_est_obligatoire(string motif)
    {
        var note = NoteDe();

        var erreur = Assert.Throws<DomainException>(() => note.Neutraliser(motif, Auteur, Maintenant));

        Assert.Equal("Le motif de la neutralisation est obligatoire.", erreur.Message);
        Assert.False(note.Neutralisee);
    }

    [Fact]
    public void Le_motif_est_borne_a_250_caracteres()
    {
        var note = NoteDe();

        Assert.Throws<DomainException>(() => note.Neutraliser(new string('x', 251), Auteur, Maintenant));
        note.Neutraliser(new string('x', 250), Auteur, Maintenant);

        Assert.True(note.Neutralisee);
    }

    [Fact]
    public void Neutraliser_deux_fois_est_refuse()
    {
        var note = NoteDe();
        note.Neutraliser("Fraude", Auteur, Maintenant);

        var erreur = Assert.Throws<DomainException>(() => note.Neutraliser("Dispense", Auteur, Maintenant));

        Assert.Equal("Cette note est déjà neutralisée.", erreur.Message);
        Assert.Equal("Fraude", note.MotifNeutralisation);
    }

    [Fact]
    public void Retablir_remet_la_note_dans_les_moyennes_et_efface_la_neutralisation()
    {
        var note = NoteDe(14m);
        note.Neutraliser("Erreur de saisie", Auteur, Maintenant);
        var autre = Guid.NewGuid();
        var plusTard = Maintenant.AddHours(2);

        note.Retablir(autre, plusTard);

        Assert.False(note.Neutralisee);
        Assert.Equal(14m, note.Valeur);
        Assert.Null(note.MotifNeutralisation);
        Assert.Null(note.NeutraliseePar);
        Assert.Null(note.DateNeutralisation);
        Assert.Equal(autre, note.ModifiePar);
        Assert.Equal(plusTard, note.DateModification);
    }

    [Fact]
    public void Retablir_une_note_qui_n_est_pas_neutralisee_est_refuse()
    {
        var note = NoteDe();

        var erreur = Assert.Throws<DomainException>(() => note.Retablir(Auteur, Maintenant));

        Assert.Equal("Cette note n'est pas neutralisée.", erreur.Message);
    }

    [Fact]
    public void Une_note_neutralisee_ne_se_modifie_pas_avant_d_etre_retablie()
    {
        var note = NoteDe(10m);
        note.Neutraliser("Fraude", Auteur, Maintenant);

        var erreur = Assert.Throws<DomainException>(() => note.Modifier(15m, false, Auteur, Maintenant));

        Assert.Equal("Cette note est neutralisée : rétablissez-la avant de la modifier.", erreur.Message);
        Assert.Equal(10m, note.Valeur);

        note.Retablir(Auteur, Maintenant);
        note.Modifier(15m, false, Auteur, Maintenant);
        Assert.Equal(15m, note.Valeur);
    }
}
