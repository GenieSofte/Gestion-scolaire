using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Domain.Tests.Regles;

/// <summary>Les motifs de neutralisation d'une note et d'annulation d'une évaluation, et le refus de saisie sur une évaluation annulée
/// (RAPPORT.md §120). Les mêmes phrases sous le champ de la modale, dans le service local et dans les handlers serveur.</summary>
public class ReglesNeutralisationEtAnnulationTests
{
    [Theory]
    [InlineData("Dispense")]
    [InlineData("Absence justifiée")]
    [InlineData("Fraude")]
    [InlineData("Erreur de saisie")]
    public void Un_motif_de_la_liste_est_valide_sans_precision(string motif)
    {
        Assert.True(ReglesNote.ValiderMotifNeutralisation(motif, null).EstValide);
        Assert.True(ReglesNote.ValiderMotifNeutralisation(motif.ToUpperInvariant(), "  ").EstValide);
    }

    [Fact]
    public void Autre_exige_une_precision()
    {
        var sans = ReglesNote.ValiderMotifNeutralisation("Autre", "  ");
        var avec = ReglesNote.ValiderMotifNeutralisation("Autre", "note reportée sur une autre évaluation");

        Assert.Equal("Précisez le motif (ex. « note reportée sur une autre évaluation »).", sans.Erreur(ReglesNote.ChampPrecision));
        Assert.True(avec.EstValide);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Parce que")]
    public void Un_motif_hors_liste_ou_absent_est_refuse(string? motif)
    {
        var resultat = ReglesNote.ValiderMotifNeutralisation(motif, "précision");

        Assert.Equal("Choisissez le motif de la neutralisation.", resultat.Erreur(ReglesNote.ChampMotif));
    }

    [Fact]
    public void Le_motif_compose_ne_depasse_pas_250_caracteres()
    {
        var trop = ReglesNote.ValiderMotifNeutralisation("Fraude", new string('x', 250));

        Assert.Equal("Le motif ne peut pas dépasser 250 caractères.", trop.Erreur(ReglesNote.ChampPrecision));
    }

    [Fact]
    public void Le_motif_enregistre_est_le_motif_suivi_de_sa_precision()
    {
        Assert.Equal("Fraude", ReglesNote.ComposerMotif(" Fraude ", null));
        Assert.Equal("Fraude", ReglesNote.ComposerMotif("Fraude", "   "));
        Assert.Equal("Autre : élève dispensé par le médecin", ReglesNote.ComposerMotif("Autre", " élève dispensé par le médecin "));
    }

    [Fact]
    public void Le_motif_d_annulation_est_obligatoire_et_borne()
    {
        Assert.Equal("Le motif de l'annulation est obligatoire (ex. « sujet diffusé avant l'épreuve »).",
            ReglesEvaluation.ValiderMotifAnnulation(" ").Erreur(ReglesEvaluation.ChampMotif));
        Assert.Equal("Le motif ne peut pas dépasser 250 caractères.",
            ReglesEvaluation.ValiderMotifAnnulation(new string('x', 251)).Erreur(ReglesEvaluation.ChampMotif));
        Assert.True(ReglesEvaluation.ValiderMotifAnnulation("Sujet diffusé").EstValide);
    }

    [Fact]
    public void Une_evaluation_annulee_refuse_toute_saisie_avec_son_nom()
    {
        var annulee = ReglesNote.ErreurEvaluationModifiable(StatutEvaluation.Brouillon, "Interro 2", annulee: true);

        Assert.Equal("L'évaluation « Interro 2 » est annulée : ses notes ne peuvent plus être modifiées. Rétablissez-la d'abord.", annulee);
        Assert.Null(ReglesNote.ErreurEvaluationModifiable(StatutEvaluation.Brouillon, "Interro 2", annulee: false));
        Assert.Equal(ReglesNote.MessageEvaluationVerrouillee("Devoir 1"), ReglesNote.ErreurEvaluationModifiable(StatutEvaluation.Validee, "Devoir 1", annulee: false));
    }
}
