using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

/// <summary>Annuler une évaluation (RAPPORT.md §120) : toute la colonne cesse de compter mais reste visible. Possible à tout statut, avec un
/// motif obligatoire, réversible ; une évaluation annulée ne se modifie, ne se soumet et ne se valide plus tant qu'elle n'est pas rétablie.</summary>
public class EvaluationAnnulationTests
{
    private static readonly Guid Auteur = Guid.NewGuid();
    private static readonly DateTime Maintenant = new(2026, 10, 22, 9, 30, 0, DateTimeKind.Utc);

    private static Evaluation Brouillon() =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Interro 2", new DateTime(2026, 10, 10), 20m, 1m);

    private static Evaluation Validee()
    {
        var evaluation = Brouillon();
        evaluation.Soumettre(Auteur, Maintenant);
        evaluation.Valider(Auteur, Maintenant);
        return evaluation;
    }

    [Fact]
    public void Une_evaluation_n_est_pas_annulee_a_sa_creation()
    {
        var evaluation = Brouillon();

        Assert.False(evaluation.Annulee);
        Assert.Null(evaluation.MotifAnnulation);
        Assert.Null(evaluation.AnnuleePar);
        Assert.Null(evaluation.DateAnnulation);
    }

    [Fact]
    public void Annuler_enregistre_motif_auteur_et_date_sans_changer_le_statut()
    {
        var evaluation = Validee();

        evaluation.Annuler("  Sujet diffusé avant l'épreuve  ", Auteur, Maintenant);

        Assert.True(evaluation.Annulee);
        Assert.Equal("Sujet diffusé avant l'épreuve", evaluation.MotifAnnulation);
        Assert.Equal(Auteur, evaluation.AnnuleePar);
        Assert.Equal(Maintenant, evaluation.DateAnnulation);
        Assert.Equal(GenieSoft.Domain.Enums.StatutEvaluation.Validee, evaluation.Statut);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Le_motif_d_annulation_est_obligatoire(string motif)
    {
        var evaluation = Brouillon();

        var erreur = Assert.Throws<DomainException>(() => evaluation.Annuler(motif, Auteur, Maintenant));

        Assert.StartsWith("Le motif de l'annulation est obligatoire", erreur.Message);
        Assert.False(evaluation.Annulee);
    }

    [Fact]
    public void Le_motif_d_annulation_est_borne_a_250_caracteres()
    {
        var evaluation = Brouillon();

        Assert.Throws<DomainException>(() => evaluation.Annuler(new string('x', 251), Auteur, Maintenant));
        evaluation.Annuler(new string('x', 250), Auteur, Maintenant);

        Assert.True(evaluation.Annulee);
    }

    [Fact]
    public void Annuler_deux_fois_est_refuse()
    {
        var evaluation = Brouillon();
        evaluation.Annuler("Faite par erreur", Auteur, Maintenant);

        var erreur = Assert.Throws<DomainException>(() => evaluation.Annuler("Autre motif", Auteur, Maintenant));

        Assert.Equal("Cette évaluation est déjà annulée.", erreur.Message);
        Assert.Equal("Faite par erreur", evaluation.MotifAnnulation);
    }

    [Fact]
    public void Retablir_remet_l_evaluation_dans_les_moyennes()
    {
        var evaluation = Validee();
        evaluation.Annuler("Faite par erreur", Auteur, Maintenant);

        evaluation.Retablir(Maintenant.AddDays(1));

        Assert.False(evaluation.Annulee);
        Assert.Null(evaluation.MotifAnnulation);
        Assert.Null(evaluation.AnnuleePar);
        Assert.Null(evaluation.DateAnnulation);
        Assert.Equal(GenieSoft.Domain.Enums.StatutEvaluation.Validee, evaluation.Statut);
    }

    [Fact]
    public void Retablir_une_evaluation_qui_n_est_pas_annulee_est_refuse()
    {
        var erreur = Assert.Throws<DomainException>(() => Brouillon().Retablir(Maintenant));

        Assert.Equal("Cette évaluation n'est pas annulée.", erreur.Message);
    }

    [Fact]
    public void Une_evaluation_annulee_ne_se_modifie_ne_se_soumet_et_ne_se_valide_plus()
    {
        var brouillon = Brouillon();
        brouillon.Annuler("Faite par erreur", Auteur, Maintenant);
        var soumise = Brouillon();
        soumise.Soumettre(Auteur, Maintenant);
        soumise.Annuler("Faite par erreur", Auteur, Maintenant);

        Assert.Throws<DomainException>(() => brouillon.Modifier("Interro 2 bis", new DateTime(2026, 10, 11), 20m, 1m, Maintenant));
        Assert.Throws<DomainException>(() => brouillon.Soumettre(Auteur, Maintenant));
        Assert.Throws<DomainException>(() => soumise.Valider(Auteur, Maintenant));

        soumise.Retablir(Maintenant);
        soumise.Valider(Auteur, Maintenant);
        Assert.Equal(GenieSoft.Domain.Enums.StatutEvaluation.Validee, soumise.Statut);
    }
}
