using System;
using System.Collections.Generic;
using System.Linq;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Notes;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Travail 22a/22b/22c : étape de chaque classe, ce qui manque en mots, grille classes × matières et pipeline.</summary>
public class AvancementPeriodeTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid(), Maths = Guid.NewGuid(), Anglais = Guid.NewGuid();

    private static EvaluationApiDto Eval(Guid classe, Guid matiere, StatutEvaluationApi statut, bool annulee = false) =>
        new(Guid.NewGuid(), Guid.Empty, classe, matiere, Guid.Empty, Guid.Empty, "Devoir", DateTime.Today, 20, 1, statut, annulee);

    private static IReadOnlyList<AvancementClasse> Calculer(IReadOnlyList<EvaluationApiDto> evaluations, Dictionary<Guid, string>? statuts = null) =>
        CalculAvancement.Calculer(
            [(A, "6e A"), (B, "6e B"), (C, "6e C")], [(Anglais, "Anglais"), (Maths, "Maths")],
            new HashSet<(Guid, Guid)> { (A, Maths), (A, Anglais), (B, Maths), (C, Maths) }, evaluations, statuts ?? []);

    [Fact]
    public void Etapes_et_ce_qui_manque()
    {
        var r = Calculer(
        [
            Eval(A, Maths, StatutEvaluationApi.Validee),                 // A : Anglais sans évaluation → Saisie
            Eval(B, Maths, StatutEvaluationApi.Validee), Eval(B, Maths, StatutEvaluationApi.Soumise), // B : à valider
            Eval(C, Maths, StatutEvaluationApi.Validee), Eval(C, Maths, StatutEvaluationApi.Brouillon, annulee: true), // C : l'annulée ne compte pas
        ]);

        Assert.Equal(EtapeClasse.Saisie, r[0].Etape);
        Assert.Equal("Sans évaluation : Anglais.", r[0].CeQuiManque);
        Assert.Equal(EtapeClasse.Validation, r[1].Etape);
        Assert.Equal("1 évaluation à valider.", r[1].CeQuiManque);
        Assert.Equal(EtapeClasse.Bulletins, r[2].Etape);
    }

    [Fact]
    public void Un_brouillon_reste_en_saisie()
    {
        var r = Calculer([Eval(C, Maths, StatutEvaluationApi.Validee), Eval(C, Maths, StatutEvaluationApi.Brouillon)]);
        Assert.Equal(EtapeClasse.Saisie, r[2].Etape);
        Assert.Equal(EtatCours.EnCours, r[2].Cellules.Single(c => c.MatiereId == Maths).Etat);
    }

    [Fact]
    public void Les_bulletins_font_avancer_vers_conseil_et_publies()
    {
        var r = Calculer([], new Dictionary<Guid, string> { [A] = ClasseBulletinLigne.LibelleGeneres, [B] = ClasseBulletinLigne.LibellePublies });
        Assert.Equal(EtapeClasse.Conseil, r[0].Etape);
        Assert.Equal(EtapeClasse.Publies, r[1].Etape);
    }

    [Fact]
    public void Grille_symboles_et_matiere_non_enseignee()
    {
        var r = Calculer([Eval(A, Maths, StatutEvaluationApi.Validee), Eval(B, Maths, StatutEvaluationApi.Brouillon)]);

        Assert.Equal(["○", "✓"], r[0].Cellules.Select(c => c.Symbole));   // Anglais vide, Maths complet
        Assert.Equal(["—", "◐"], r[1].Cellules.Select(c => c.Symbole));   // Anglais non enseigné en 6e B
        Assert.False(r[1].Cellules[0].EstCliquable);
    }

    [Fact]
    public void Pipeline_compte_et_phrase_d_action()
    {
        var r = Calculer([Eval(B, Maths, StatutEvaluationApi.Validee), Eval(C, Maths, StatutEvaluationApi.Validee)]);
        var pipeline = CalculAvancement.Pipeline(r);

        Assert.Equal([1, 0, 2, 0, 0], pipeline.Select(e => e.Nombre));
        Assert.Equal(2.0 / 3, pipeline[2].Part, 6);
        Assert.Equal("1 classe en saisie : complétez les notes avant de générer les bulletins.", CalculAvancement.PhraseAction(r));
    }
}
