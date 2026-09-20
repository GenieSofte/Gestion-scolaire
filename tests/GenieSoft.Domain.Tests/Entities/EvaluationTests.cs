using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class EvaluationTests
{
    private static DateTime Maintenant => new(2026, 9, 5, 10, 0, 0, DateTimeKind.Utc);

    private static Evaluation CreerEvaluation() => new(
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        "Devoir n°1", new DateTime(2026, 9, 10, 0, 0, 0, DateTimeKind.Utc), 20, 1);

    [Fact]
    public void Constructeur_cree_une_evaluation_en_brouillon()
    {
        var evaluation = CreerEvaluation();

        Assert.NotEqual(Guid.Empty, evaluation.Id);
        Assert.Equal(StatutEvaluation.Brouillon, evaluation.Statut);
        Assert.Null(evaluation.SoumisPar);
        Assert.Null(evaluation.ValidePar);
    }

    [Fact]
    public void Constructeur_normalise_la_date_devaluation_en_kind_utc()
    {
        var date = new DateTime(2026, 9, 10, 0, 0, 0, DateTimeKind.Unspecified);
        var evaluation = new Evaluation(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "Devoir n°1", date);

        Assert.Equal(DateTimeKind.Utc, evaluation.DateEvaluation.Kind);
        Assert.Equal(date.Ticks, evaluation.DateEvaluation.Ticks);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_vide()
    {
        Assert.Throws<DomainException>(() => new Evaluation(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "", new DateTime(2026, 9, 10, 0, 0, 0, DateTimeKind.Utc)));
    }

    [Fact]
    public void Modifier_met_a_jour_les_champs_tant_que_brouillon()
    {
        var evaluation = CreerEvaluation();
        var nouvelleDate = new DateTime(2026, 9, 15, 0, 0, 0, DateTimeKind.Utc);

        evaluation.Modifier("Devoir n°1 bis", nouvelleDate, 10, 2, Maintenant);

        Assert.Equal("Devoir n°1 bis", evaluation.Nom);
        Assert.Equal(nouvelleDate, evaluation.DateEvaluation);
        Assert.Equal(10, evaluation.NoteMaximale);
        Assert.Equal(2, evaluation.Coefficient);
        Assert.Equal(Maintenant, evaluation.DateModification);
    }

    [Fact]
    public void Modifier_refuse_un_nom_vide()
    {
        var evaluation = CreerEvaluation();

        Assert.Throws<DomainException>(() => evaluation.Modifier("", Maintenant, null, null, Maintenant));
    }

    [Fact]
    public void Modifier_refuse_si_letat_nest_plus_brouillon()
    {
        var evaluation = CreerEvaluation();
        evaluation.Soumettre(Guid.NewGuid(), Maintenant);

        Assert.Throws<DomainException>(() => evaluation.Modifier("Devoir n°1 bis", Maintenant, null, null, Maintenant));
    }

    [Fact]
    public void Soumettre_passe_de_brouillon_a_soumise()
    {
        var evaluation = CreerEvaluation();
        var soumisPar = Guid.NewGuid();

        evaluation.Soumettre(soumisPar, Maintenant);

        Assert.Equal(StatutEvaluation.Soumise, evaluation.Statut);
        Assert.Equal(soumisPar, evaluation.SoumisPar);
    }

    [Fact]
    public void Soumettre_refuse_si_letat_nest_pas_brouillon()
    {
        var evaluation = CreerEvaluation();
        evaluation.Soumettre(Guid.NewGuid(), Maintenant);

        Assert.Throws<DomainException>(() => evaluation.Soumettre(Guid.NewGuid(), Maintenant));
    }

    [Fact]
    public void Valider_passe_de_soumise_a_validee()
    {
        var evaluation = CreerEvaluation();
        evaluation.Soumettre(Guid.NewGuid(), Maintenant);
        var validePar = Guid.NewGuid();

        evaluation.Valider(validePar, Maintenant);

        Assert.Equal(StatutEvaluation.Validee, evaluation.Statut);
        Assert.Equal(validePar, evaluation.ValidePar);
    }

    [Fact]
    public void Valider_refuse_si_letat_nest_pas_soumise()
    {
        var evaluation = CreerEvaluation();

        Assert.Throws<DomainException>(() => evaluation.Valider(Guid.NewGuid(), Maintenant));
    }

    [Fact]
    public void Valider_refuse_un_saut_direct_de_brouillon_a_validee()
    {
        var evaluation = CreerEvaluation();
        evaluation.Soumettre(Guid.NewGuid(), Maintenant);
        evaluation.Valider(Guid.NewGuid(), Maintenant);

        Assert.Throws<DomainException>(() => evaluation.Valider(Guid.NewGuid(), Maintenant));
    }
}
