using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

/// <summary>Ce que le conseil de classe décide pour un élève, une classe et une période (RAPPORT.md §121).</summary>
public class DecisionConseilClasseTests
{
    private static readonly Guid Etablissement = Guid.NewGuid();
    private static readonly Guid Auteur = Guid.NewGuid();
    private static readonly DateTime Maintenant = new(2026, 10, 23, 9, 0, 0, DateTimeKind.Utc);

    private static DecisionConseilClasse Nouvelle(
        string? conduite = "Bien", string? travail = null, string? distinction = "Félicitations", string? decision = "Passe",
        string? appreciation = "Excellent trimestre.", string? motif = null) =>
        new(Etablissement, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), conduite, travail, distinction, decision, appreciation, motif, Auteur);

    [Fact]
    public void Les_choix_sont_gardes_et_un_choix_vide_devient_null()
    {
        var decision = Nouvelle(conduite: "  Bien ", travail: "   ", distinction: "", decision: "Passe");

        Assert.Equal("Bien", decision.Conduite);
        Assert.Null(decision.Travail);
        Assert.Null(decision.Distinction);
        Assert.Equal("Passe", decision.Decision);
        Assert.Equal(Auteur, decision.AuteurId);
        Assert.NotEqual(Guid.Empty, decision.Id);
    }

    [Fact]
    public void L_eleve_la_classe_et_la_periode_sont_obligatoires()
    {
        Assert.Equal("L'élève est obligatoire.",
            Assert.Throws<DomainException>(() => new DecisionConseilClasse(Etablissement, Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, null, null, Auteur)).Message);
        Assert.Equal("La classe est obligatoire.",
            Assert.Throws<DomainException>(() => new DecisionConseilClasse(Etablissement, Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), null, null, null, null, null, null, Auteur)).Message);
        Assert.Equal("La période est obligatoire.",
            Assert.Throws<DomainException>(() => new DecisionConseilClasse(Etablissement, Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, null, null, null, null, null, null, Auteur)).Message);
    }

    [Fact]
    public void Une_ligne_entierement_vide_est_permise()
    {
        var decision = Nouvelle(null, null, null, null, null, null);

        Assert.Null(decision.Conduite);
        Assert.Null(decision.Decision);
        Assert.Null(decision.AppreciationGenerale);
    }

    [Fact]
    public void L_appreciation_generale_est_limitee_a_300_caracteres()
    {
        Nouvelle(appreciation: new string('x', 300));

        var erreur = Assert.Throws<DomainException>(() => Nouvelle(appreciation: new string('x', 301)));

        Assert.Equal("L'appréciation générale ne peut pas dépasser 300 caractères.", erreur.Message);
    }

    [Fact]
    public void Un_choix_trop_long_est_refuse()
    {
        var erreur = Assert.Throws<DomainException>(() => Nouvelle(conduite: new string('x', 81)));

        Assert.Equal("La conduite ne peut pas dépasser 80 caractères.", erreur.Message);
    }

    [Fact]
    public void Enregistrer_remplace_tous_les_choix_et_marque_la_modification()
    {
        var decision = Nouvelle();
        var autre = Guid.NewGuid();

        decision.Enregistrer("Passable", "Avertissement", null, "Redouble", "À revoir.", "Absences nombreuses et notes en baisse.", autre, Maintenant);

        Assert.Equal("Passable", decision.Conduite);
        Assert.Equal("Avertissement", decision.Travail);
        Assert.Null(decision.Distinction);
        Assert.Equal("Redouble", decision.Decision);
        Assert.Equal("À revoir.", decision.AppreciationGenerale);
        Assert.Equal("Absences nombreuses et notes en baisse.", decision.MotifEcart);
        Assert.Equal(autre, decision.AuteurId);
        Assert.Equal(Maintenant, decision.DateModification);
    }

    [Fact]
    public void Enregistrer_avec_un_texte_invalide_garde_les_anciens_choix()
    {
        var decision = Nouvelle();

        Assert.Throws<DomainException>(() => decision.Enregistrer("Mal", null, null, null, new string('x', 301), null, Auteur, Maintenant));

        Assert.Equal("Bien", decision.Conduite);
        Assert.Null(decision.DateModification);
    }

    [Fact]
    public void Une_baisse_de_conduite_est_gardee_avec_son_motif()
    {
        var decision = new DecisionConseilClasse(Etablissement, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, null, null, Auteur,
            noteConduite: 14m, motifConduite: "  Exclusion de trois jours ", noteConduiteParDefaut: 18m);

        Assert.Equal(14m, decision.NoteConduite);
        Assert.Equal("Exclusion de trois jours", decision.MotifConduite);
    }

    [Fact]
    public void Une_note_de_conduite_egale_au_defaut_est_enregistree_vide()
    {
        var decision = new DecisionConseilClasse(Etablissement, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, null, null, Auteur,
            noteConduite: 18m, motifConduite: "Rien", noteConduiteParDefaut: 18m);

        Assert.Null(decision.NoteConduite);
        Assert.Null(decision.MotifConduite);
    }

    [Fact]
    public void Une_note_de_conduite_au_dessus_du_defaut_est_refusee()
    {
        var erreur = Assert.Throws<DomainException>(() => new DecisionConseilClasse(Etablissement, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            null, null, null, null, null, null, Auteur, noteConduite: 19m, motifConduite: "Exemplaire", noteConduiteParDefaut: 18m));

        Assert.Equal("La note de conduite doit être comprise entre 0 et 18.", erreur.Message);
    }

    [Fact]
    public void Enregistrer_sans_note_de_conduite_efface_la_baisse()
    {
        var decision = new DecisionConseilClasse(Etablissement, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, null, null, Auteur,
            noteConduite: 14m, motifConduite: "Exclusion", noteConduiteParDefaut: 18m);

        decision.Enregistrer(null, null, null, null, null, null, Auteur, Maintenant, noteConduite: null, motifConduite: "ignoré", noteConduiteParDefaut: 18m);

        Assert.Null(decision.NoteConduite);
        Assert.Null(decision.MotifConduite);
    }
}
