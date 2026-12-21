using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.SynthesesPeriodeEleve.Commands.GenererSynthesesPeriode;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.SynthesesPeriodeEleve;

public class GenererSynthesesPeriodeHandlerTests
{
    private static (Guid EtablissementId, Guid ClasseId, Guid PeriodeId, Guid NiveauClasseId, Guid AnneeScolaireId) Contexte()
        => (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    private static GenererSynthesesPeriodeHandler CreerHandler(
        (Guid EtablissementId, Guid ClasseId, Guid PeriodeId, Guid NiveauClasseId, Guid AnneeScolaireId) ctx,
        out Mock<ISynthesePeriodeEleveRepository> syntheses,
        Classe? classeRetournee = null,
        PeriodeNotation? periodeRetournee = null,
        IReadOnlyList<Inscription>? inscriptions = null,
        IReadOnlyList<Evaluation>? evaluations = null,
        IReadOnlyList<Note>? notes = null,
        IReadOnlyList<CoefficientMatiere>? coefficients = null,
        IReadOnlyList<SynthesePeriodeEleve>? synthesesExistantes = null,
        IReadOnlyCollection<Guid>? elevesPartis = null,
        IReadOnlyList<TypeEvaluation>? types = null,
        IReadOnlyList<Matiere>? matieres = null,
        Etablissement? etablissement = null,
        IReadOnlyList<DecisionConseilClasse>? decisions = null)
    {
        var classes = new Mock<IClasseRepository>();
        classes.Setup(c => c.ObtenirParIdAsync(ctx.ClasseId, ctx.EtablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(classeRetournee ?? new Classe(ctx.EtablissementId, "6e A", ctx.NiveauClasseId, ctx.AnneeScolaireId, Cycle.College, TypeEnseignement.General));

        var periodes = new Mock<IPeriodeNotationRepository>();
        periodes.Setup(p => p.ObtenirParIdAsync(ctx.PeriodeId, ctx.EtablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(periodeRetournee ?? new PeriodeNotation(ctx.EtablissementId, ctx.AnneeScolaireId, "Trimestre 1", DateTime.UtcNow, DateTime.UtcNow.AddMonths(3)));

        var inscriptionsRepo = new Mock<IInscriptionRepository>();
        inscriptionsRepo.Setup(i => i.ObtenirToutesAsync(ctx.EtablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(inscriptions ?? new List<Inscription>());

        var evaluationsRepo = new Mock<IEvaluationRepository>();
        evaluationsRepo.Setup(e => e.ObtenirToutesAsync(ctx.EtablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(evaluations ?? new List<Evaluation>());

        var notesRepo = new Mock<INoteRepository>();
        notesRepo.Setup(n => n.ObtenirToutesAsync(ctx.EtablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(notes ?? new List<Note>());

        // Par défaut, chaque matière évaluée a un coefficient 1 : un coefficient manquant est désormais refusé (§114, F5).
        var coefficientsParDefaut = (evaluations ?? new List<Evaluation>()).Select(e => e.MatiereId).Distinct()
            .Select(m => new CoefficientMatiere(ctx.EtablissementId, m, ctx.NiveauClasseId, ctx.AnneeScolaireId, 1m))
            .ToList();
        var coefficientsRepo = new Mock<ICoefficientMatiereRepository>();
        coefficientsRepo.Setup(c => c.ObtenirTousAsync(ctx.EtablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(coefficients ?? coefficientsParDefaut);

        // Chaque inscrit a une fiche élève active, sauf ceux déclarés partis.
        var elevesRepo = new Mock<IEleveRepository>();
        elevesRepo.Setup(e => e.ObtenirTousAsync(ctx.EtablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((inscriptions ?? new List<Inscription>()).Select(i => i.EleveId).Distinct().Select(id =>
            {
                var eleve = new Eleve(id, ctx.EtablissementId, "M-" + id.ToString("N")[..6], "Prénom", "NOM", DateTime.UtcNow.AddYears(-12), Guid.NewGuid());
                if (elevesPartis?.Contains(id) == true)
                    eleve.ChangerStatut(Guid.NewGuid(), compteCommeActif: false, DateTime.UtcNow);
                return eleve;
            }).ToList());

        var matieresRepo = new Mock<IMatiereRepository>();
        matieresRepo.Setup(m => m.ObtenirToutesAsync(ctx.EtablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(matieres ?? new List<Matiere>());

        syntheses = new Mock<ISynthesePeriodeEleveRepository>();
        syntheses.Setup(s => s.ObtenirTousAsync(ctx.EtablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(synthesesExistantes ?? new List<SynthesePeriodeEleve>());

        var uow = new Mock<IUnitOfWork>();

        return new GenererSynthesesPeriodeHandler(
            classes.Object, periodes.Object, inscriptionsRepo.Object, evaluationsRepo.Object, notesRepo.Object,
            coefficientsRepo.Object, syntheses.Object, elevesRepo.Object, matieresRepo.Object, TypesEvaluationVides(types), uow.Object,
            new Mock<INiveauClasseRepository>().Object, GabaritsVides(ctx.EtablissementId),
            EtablissementRetourne(etablissement), DecisionsRetournees(decisions));
    }

    private static IEtablissementRepository EtablissementRetourne(Etablissement? etablissement)
    {
        var repo = new Mock<IEtablissementRepository>();
        repo.Setup(r => r.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);
        return repo.Object;
    }

    private static IDecisionConseilClasseRepository DecisionsRetournees(IReadOnlyList<DecisionConseilClasse>? decisions)
    {
        var repo = new Mock<IDecisionConseilClasseRepository>();
        repo.Setup(r => r.ObtenirParClassePeriodeAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(decisions ?? new List<DecisionConseilClasse>());
        return repo.Object;
    }

    /// <summary>Spec 2026-11-06 : avec une conduite par défaut, la note du conseil remplace les évaluations de conduite.
    /// Mathématiques 15 (coefficient 1), conduite baissée à 13 (coefficient 1) : moyenne générale 14.</summary>
    [Fact]
    public async Task Handle_applique_la_note_de_conduite_du_conseil()
    {
        var ctx = Contexte();
        var eleve = Guid.NewGuid();
        var maths = new Matiere(ctx.EtablissementId, "Mathématiques");
        var conduite = new Matiere(ctx.EtablissementId, "Conduite");
        var devoir = new Evaluation(ctx.EtablissementId, ctx.PeriodeId, ctx.ClasseId, maths.Id, Guid.NewGuid(), Guid.NewGuid(), "Devoir 1", DateTime.UtcNow, noteMaximale: 20);
        devoir.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
        devoir.Valider(Guid.NewGuid(), DateTime.UtcNow);
        var etablissement = new Etablissement(Guid.NewGuid(), "EPP test", Secteur.Prive);
        etablissement.ModifierParametresAcademiques(10m, 5, 60, true, false, DateTime.UtcNow, 18m);
        var decision = new DecisionConseilClasse(ctx.EtablissementId, eleve, ctx.ClasseId, ctx.PeriodeId, null, null, null, null, null, null, Guid.NewGuid(),
            noteConduite: 13m, motifConduite: "Exclusion de trois jours", noteConduiteParDefaut: 18m);
        var handler = CreerHandler(ctx, out var syntheses,
            inscriptions: [new Inscription(ctx.EtablissementId, eleve, ctx.AnneeScolaireId, ctx.ClasseId, TypeInscription.Nouvelle)],
            evaluations: [devoir],
            notes: [new Note(ctx.EtablissementId, devoir.Id, eleve, valeur: 15m)],
            coefficients:
            [
                new CoefficientMatiere(ctx.EtablissementId, maths.Id, ctx.NiveauClasseId, ctx.AnneeScolaireId, 1m),
                new CoefficientMatiere(ctx.EtablissementId, conduite.Id, ctx.NiveauClasseId, ctx.AnneeScolaireId, 1m),
            ],
            matieres: [maths, conduite], etablissement: etablissement, decisions: [decision]);

        await handler.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None);

        syntheses.Verify(s => s.Ajouter(It.Is<GenieSoft.Domain.Entities.SynthesePeriodeEleve>(x => x.EleveId == eleve && x.MoyenneGenerale == 14m)), Times.Once);
    }

    /// <summary>Conduite automatique sans matière Conduite : mathématiques 15 (coefficient 1), conduite 18 (coefficient 2 de l'école),
    /// moyenne (15 + 36) ÷ 3 = 17. Les moyennes par matière ne contiennent que les matières : la génération des bulletins exige un
    /// coefficient de niveau pour chacune.</summary>
    [Fact]
    public async Task Handle_compte_la_conduite_automatique_avec_le_coefficient_de_l_ecole()
    {
        var ctx = Contexte();
        var eleve = Guid.NewGuid();
        var maths = new Matiere(ctx.EtablissementId, "Mathématiques");
        var devoir = new Evaluation(ctx.EtablissementId, ctx.PeriodeId, ctx.ClasseId, maths.Id, Guid.NewGuid(), Guid.NewGuid(), "Devoir 1", DateTime.UtcNow, noteMaximale: 20);
        devoir.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
        devoir.Valider(Guid.NewGuid(), DateTime.UtcNow);
        var etablissement = new Etablissement(Guid.NewGuid(), "EPP test", Secteur.Prive);
        etablissement.ModifierParametresAcademiques(10m, 5, 60, true, false, DateTime.UtcNow, 18m, 2m);
        var handler = CreerHandler(ctx, out var syntheses,
            inscriptions: [new Inscription(ctx.EtablissementId, eleve, ctx.AnneeScolaireId, ctx.ClasseId, TypeInscription.Nouvelle)],
            evaluations: [devoir],
            notes: [new Note(ctx.EtablissementId, devoir.Id, eleve, valeur: 15m)],
            coefficients: [new CoefficientMatiere(ctx.EtablissementId, maths.Id, ctx.NiveauClasseId, ctx.AnneeScolaireId, 1m)],
            matieres: [maths], etablissement: etablissement, decisions: []);

        await handler.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None);

        syntheses.Verify(s => s.Ajouter(It.Is<GenieSoft.Domain.Entities.SynthesePeriodeEleve>(x =>
            x.EleveId == eleve && x.MoyenneGenerale == 17m && !x.MoyennesMatieres!.Contains(Guid.Empty.ToString()))), Times.Once);
    }

    /// <summary>RAPPORT.md §224 : Awa a changé de classe pendant le trimestre. Son 12 de l'ancienne classe compte avec son 16 de la
    /// nouvelle : moyenne 14. Le 20 d'un élève resté dans l'ancienne classe n'entre pas dans le calcul ; Bintou garde son 10.</summary>
    [Fact]
    public async Task Handle_compte_les_notes_d_un_eleve_venu_d_une_autre_classe_pendant_la_periode()
    {
        var ctx = Contexte();
        var (awa, bintou, reste, ancienneClasse) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var maths = new Matiere(ctx.EtablissementId, "Mathématiques");
        Evaluation Devoir(Guid classeId, string nom)
        {
            var devoir = new Evaluation(ctx.EtablissementId, ctx.PeriodeId, classeId, maths.Id, Guid.NewGuid(), Guid.NewGuid(), nom, DateTime.UtcNow, noteMaximale: 20);
            devoir.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
            devoir.Valider(Guid.NewGuid(), DateTime.UtcNow);
            return devoir;
        }
        var avant = Devoir(ancienneClasse, "Devoir 1");
        var apres = Devoir(ctx.ClasseId, "Devoir 2");
        var handler = CreerHandler(ctx, out var syntheses,
            inscriptions:
            [
                new Inscription(ctx.EtablissementId, awa, ctx.AnneeScolaireId, ctx.ClasseId, TypeInscription.Nouvelle),
                new Inscription(ctx.EtablissementId, bintou, ctx.AnneeScolaireId, ctx.ClasseId, TypeInscription.Nouvelle),
                new Inscription(ctx.EtablissementId, reste, ctx.AnneeScolaireId, ancienneClasse, TypeInscription.Nouvelle),
            ],
            evaluations: [avant, apres],
            notes:
            [
                new Note(ctx.EtablissementId, avant.Id, awa, valeur: 12m), new Note(ctx.EtablissementId, avant.Id, reste, valeur: 20m),
                new Note(ctx.EtablissementId, apres.Id, awa, valeur: 16m), new Note(ctx.EtablissementId, apres.Id, bintou, valeur: 10m),
            ],
            matieres: [maths]);

        await handler.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None);

        syntheses.Verify(s => s.Ajouter(It.Is<GenieSoft.Domain.Entities.SynthesePeriodeEleve>(x => x.EleveId == awa && x.MoyenneGenerale == 14m)), Times.Once);
        syntheses.Verify(s => s.Ajouter(It.Is<GenieSoft.Domain.Entities.SynthesePeriodeEleve>(x => x.EleveId == bintou && x.MoyenneGenerale == 10m)), Times.Once);
        syntheses.Verify(s => s.Ajouter(It.Is<GenieSoft.Domain.Entities.SynthesePeriodeEleve>(x => x.EleveId == reste)), Times.Never);
    }

    /// <summary>Aucun modèle de bulletin enregistré : le moteur retombe sur le modèle intégré « Collège / lycée » (ChoixModeleBulletin).</summary>
    private static IGabaritBulletinRepository GabaritsVides(Guid etablissementId)
    {
        var gabarits = new Mock<IGabaritBulletinRepository>();
        gabarits.Setup(g => g.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(new List<GabaritBulletin>());
        return gabarits.Object;
    }

    /// <summary>Aucun type d'évaluation connu : toutes les évaluations comptent dans les notes de classe (déduction
    /// prudente de ClassementProvisoire), comme avant le moteur unique.</summary>
    private static ITypeEvaluationRepository TypesEvaluationVides(IReadOnlyList<TypeEvaluation>? connus = null)
    {
        var types = new Mock<ITypeEvaluationRepository>();
        types.Setup(r => r.ObtenirTousAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>())).ReturnsAsync(connus ?? new List<TypeEvaluation>());
        return types.Object;
    }

    /// <summary>Moteur unique (RAPPORT.md §116) : la composition forme sa propre composante, comme sur le bulletin papier —
    /// moyenne de la matière = (moyenne des devoirs + composition) ÷ 2 = (10 + 14) ÷ 2 = 12, et non plus la moyenne des
    /// trois notes mélangées (11,33).</summary>
    [Fact]
    public async Task Handle_fait_la_moyenne_des_notes_de_classe_et_de_la_composition()
    {
        var ctx = Contexte();
        var eleve = Guid.NewGuid();
        var maths = Guid.NewGuid();
        var devoir = new TypeEvaluation("DEV", "Devoir surveillé", false, ctx.EtablissementId);
        var composition = new TypeEvaluation("COMP", "Composition", false, ctx.EtablissementId);

        Evaluation Evaluation(TypeEvaluation type, string nom)
        {
            var evaluation = new Evaluation(ctx.EtablissementId, ctx.PeriodeId, ctx.ClasseId, maths, Guid.NewGuid(), type.Id, nom, DateTime.UtcNow, noteMaximale: 20);
            evaluation.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
            evaluation.Valider(Guid.NewGuid(), DateTime.UtcNow);
            return evaluation;
        }

        var d1 = Evaluation(devoir, "Devoir 1");
        var d2 = Evaluation(devoir, "Devoir 2");
        var compo = Evaluation(composition, "Composition");
        var notes = new List<Note>
        {
            new(ctx.EtablissementId, d1.Id, eleve, valeur: 8m),
            new(ctx.EtablissementId, d2.Id, eleve, valeur: 12m),
            new(ctx.EtablissementId, compo.Id, eleve, valeur: 14m),
        };
        var inscriptions = new List<Inscription> { new(ctx.EtablissementId, eleve, ctx.AnneeScolaireId, ctx.ClasseId, TypeInscription.Nouvelle) };

        var handler = CreerHandler(ctx, out var syntheses,
            evaluations: new List<Evaluation> { d1, d2, compo }, notes: notes, inscriptions: inscriptions, types: new List<TypeEvaluation> { devoir, composition });
        var captures = new List<SynthesePeriodeEleve>();
        syntheses.Setup(s => s.Ajouter(It.IsAny<SynthesePeriodeEleve>())).Callback<SynthesePeriodeEleve>(s => captures.Add(s));

        await handler.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None);

        Assert.Equal(12m, Assert.Single(captures).MoyenneGenerale);
    }

    /// <summary>RAPPORT.md §120 : une évaluation annulée reste visible mais ne compte plus dans la moyenne (jamais supprimée).</summary>
    [Fact]
    public async Task Handle_ignore_une_evaluation_annulee()
    {
        var ctx = Contexte();
        var eleve = Guid.NewGuid();
        var maths = Guid.NewGuid();

        Evaluation Validee(string nom)
        {
            var evaluation = new Evaluation(ctx.EtablissementId, ctx.PeriodeId, ctx.ClasseId, maths, Guid.NewGuid(), Guid.NewGuid(), nom, DateTime.UtcNow, noteMaximale: 20);
            evaluation.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
            evaluation.Valider(Guid.NewGuid(), DateTime.UtcNow);
            return evaluation;
        }

        var d1 = Validee("Devoir 1");
        var d2 = Validee("Devoir 2");
        d2.Annuler("Sujet diffusé avant l'épreuve", Guid.NewGuid(), DateTime.UtcNow);
        var notes = new List<Note>
        {
            new(ctx.EtablissementId, d1.Id, eleve, valeur: 8m),
            new(ctx.EtablissementId, d2.Id, eleve, valeur: 18m),
        };
        var inscriptions = new List<Inscription> { new(ctx.EtablissementId, eleve, ctx.AnneeScolaireId, ctx.ClasseId, TypeInscription.Nouvelle) };

        var handler = CreerHandler(ctx, out var syntheses, evaluations: new List<Evaluation> { d1, d2 }, notes: notes, inscriptions: inscriptions);
        var captures = new List<SynthesePeriodeEleve>();
        syntheses.Setup(s => s.Ajouter(It.IsAny<SynthesePeriodeEleve>())).Callback<SynthesePeriodeEleve>(s => captures.Add(s));

        await handler.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None);

        Assert.Equal(8m, Assert.Single(captures).MoyenneGenerale);
    }

    /// <summary>RAPPORT.md §120 : une note neutralisée reste visible mais ne compte plus (ni dans la moyenne de la matière, ni dans le rang).</summary>
    [Fact]
    public async Task Handle_ignore_une_note_neutralisee()
    {
        var ctx = Contexte();
        var eleve = Guid.NewGuid();
        var maths = Guid.NewGuid();

        Evaluation Validee(string nom)
        {
            var evaluation = new Evaluation(ctx.EtablissementId, ctx.PeriodeId, ctx.ClasseId, maths, Guid.NewGuid(), Guid.NewGuid(), nom, DateTime.UtcNow, noteMaximale: 20);
            evaluation.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
            evaluation.Valider(Guid.NewGuid(), DateTime.UtcNow);
            return evaluation;
        }

        var d1 = Validee("Devoir 1");
        var d2 = Validee("Devoir 2");
        var fraude = new Note(ctx.EtablissementId, d2.Id, eleve, valeur: 18m);
        fraude.Neutraliser("Fraude", Guid.NewGuid(), DateTime.UtcNow);
        var notes = new List<Note> { new(ctx.EtablissementId, d1.Id, eleve, valeur: 8m), fraude };
        var inscriptions = new List<Inscription> { new(ctx.EtablissementId, eleve, ctx.AnneeScolaireId, ctx.ClasseId, TypeInscription.Nouvelle) };

        var handler = CreerHandler(ctx, out var syntheses, evaluations: new List<Evaluation> { d1, d2 }, notes: notes, inscriptions: inscriptions);
        var captures = new List<SynthesePeriodeEleve>();
        syntheses.Setup(s => s.Ajouter(It.IsAny<SynthesePeriodeEleve>())).Callback<SynthesePeriodeEleve>(s => captures.Add(s));

        await handler.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None);

        Assert.Equal(8m, Assert.Single(captures).MoyenneGenerale);
    }

    [Fact]
    public async Task Handle_calcule_la_moyenne_ponderee_et_le_rang_de_deux_eleves()
    {
        var ctx = Contexte();
        var eleve1 = Guid.NewGuid();
        var eleve2 = Guid.NewGuid();
        var matiereFrancais = Guid.NewGuid();
        var matiereMaths = Guid.NewGuid();

        var evalFrancais = new Evaluation(ctx.EtablissementId, ctx.PeriodeId, ctx.ClasseId, matiereFrancais, Guid.NewGuid(), Guid.NewGuid(), "Devoir 1", DateTime.UtcNow, noteMaximale: 20);
        evalFrancais.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
        evalFrancais.Valider(Guid.NewGuid(), DateTime.UtcNow);

        var evalMaths = new Evaluation(ctx.EtablissementId, ctx.PeriodeId, ctx.ClasseId, matiereMaths, Guid.NewGuid(), Guid.NewGuid(), "Devoir 1", DateTime.UtcNow, noteMaximale: 10);
        evalMaths.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
        evalMaths.Valider(Guid.NewGuid(), DateTime.UtcNow);

        var notes = new List<Note>
        {
            new(ctx.EtablissementId, evalFrancais.Id, eleve1, valeur: 16m),   // 16/20 = 16
            new(ctx.EtablissementId, evalMaths.Id, eleve1, valeur: 8m),      // 8/10 -> normalisé /20 = 16
            new(ctx.EtablissementId, evalFrancais.Id, eleve2, valeur: 10m),  // 10/20 = 10
            new(ctx.EtablissementId, evalMaths.Id, eleve2, valeur: 5m),      // 5/10 -> normalisé /20 = 10
        };

        var coefficients = new List<CoefficientMatiere>
        {
            new(ctx.EtablissementId, matiereFrancais, ctx.NiveauClasseId, ctx.AnneeScolaireId, 3m),
            new(ctx.EtablissementId, matiereMaths, ctx.NiveauClasseId, ctx.AnneeScolaireId, 2m),
        };

        var inscriptions = new List<Inscription>
        {
            new(ctx.EtablissementId, eleve1, ctx.AnneeScolaireId, ctx.ClasseId, TypeInscription.Nouvelle),
            new(ctx.EtablissementId, eleve2, ctx.AnneeScolaireId, ctx.ClasseId, TypeInscription.Nouvelle),
        };

        var handler = CreerHandler(ctx, out var syntheses,
            evaluations: new List<Evaluation> { evalFrancais, evalMaths }, notes: notes, coefficients: coefficients, inscriptions: inscriptions);

        var captures = new List<SynthesePeriodeEleve>();
        syntheses.Setup(s => s.Ajouter(It.IsAny<SynthesePeriodeEleve>())).Callback<SynthesePeriodeEleve>(s => captures.Add(s));

        await handler.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None);

        Assert.Equal(2, captures.Count);
        var syntheseEleve1 = captures.Single(s => s.EleveId == eleve1);
        var syntheseEleve2 = captures.Single(s => s.EleveId == eleve2);

        // eleve1 : (16*3 + 16*2) / 5 = 16.00 ; eleve2 : (10*3 + 10*2) / 5 = 10.00
        Assert.Equal(16.00m, syntheseEleve1.MoyenneGenerale);
        Assert.Equal(10.00m, syntheseEleve2.MoyenneGenerale);
        Assert.Equal(1, syntheseEleve1.Rang);
        Assert.Equal(2, syntheseEleve2.Rang);
        Assert.Equal(2, syntheseEleve1.EffectifClasse);
        syntheses.Verify(s => s.Ajouter(It.IsAny<SynthesePeriodeEleve>()), Times.Exactly(2));
    }

    [Fact]
    public async Task Handle_pondere_la_moyenne_de_matiere_par_le_coefficient_de_chaque_evaluation()
    {
        // Corrige le 2026-09-20 : Evaluation.Coefficient était jusqu'ici
        // totalement ignoré du calcul (simple moyenne arithmétique des
        // évaluations d'une même matière) — ce test couvre le cas qui aurait
        // révélé le bug (deux évaluations de coefficients différents pour la
        // même matière).
        var ctx = Contexte();
        var eleve = Guid.NewGuid();
        var matiere = Guid.NewGuid();

        var devoir = new Evaluation(ctx.EtablissementId, ctx.PeriodeId, ctx.ClasseId, matiere, Guid.NewGuid(), Guid.NewGuid(), "Devoir", DateTime.UtcNow, noteMaximale: 20, coefficient: 1m);
        devoir.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
        devoir.Valider(Guid.NewGuid(), DateTime.UtcNow);

        var composition = new Evaluation(ctx.EtablissementId, ctx.PeriodeId, ctx.ClasseId, matiere, Guid.NewGuid(), Guid.NewGuid(), "Composition", DateTime.UtcNow, noteMaximale: 20, coefficient: 2m);
        composition.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
        composition.Valider(Guid.NewGuid(), DateTime.UtcNow);

        var notes = new List<Note>
        {
            new(ctx.EtablissementId, devoir.Id, eleve, valeur: 10m),
            new(ctx.EtablissementId, composition.Id, eleve, valeur: 16m),
        };
        var inscriptions = new List<Inscription> { new(ctx.EtablissementId, eleve, ctx.AnneeScolaireId, ctx.ClasseId, TypeInscription.Nouvelle) };

        var handler = CreerHandler(ctx, out var syntheses,
            evaluations: new List<Evaluation> { devoir, composition }, notes: notes, inscriptions: inscriptions);
        var captures = new List<SynthesePeriodeEleve>();
        syntheses.Setup(s => s.Ajouter(It.IsAny<SynthesePeriodeEleve>())).Callback<SynthesePeriodeEleve>(s => captures.Add(s));

        await handler.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None);

        // (10*1 + 16*2) / (1+2) = 14.00 — une simple moyenne arithmétique aurait donné 13.00.
        Assert.Equal(14.00m, captures.Single().MoyenneGenerale);
    }

    [Fact]
    public async Task Handle_compte_une_note_absente_comme_zero()
    {
        var ctx = Contexte();
        var eleve = Guid.NewGuid();
        var matiere = Guid.NewGuid();

        var evaluation = new Evaluation(ctx.EtablissementId, ctx.PeriodeId, ctx.ClasseId, matiere, Guid.NewGuid(), Guid.NewGuid(), "Devoir 1", DateTime.UtcNow, noteMaximale: 20);
        evaluation.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
        evaluation.Valider(Guid.NewGuid(), DateTime.UtcNow);

        var notes = new List<Note> { new(ctx.EtablissementId, evaluation.Id, eleve, valeur: null, absent: true) };
        var inscriptions = new List<Inscription> { new(ctx.EtablissementId, eleve, ctx.AnneeScolaireId, ctx.ClasseId, TypeInscription.Nouvelle) };

        var handler = CreerHandler(ctx, out var syntheses, evaluations: new List<Evaluation> { evaluation }, notes: notes, inscriptions: inscriptions);
        var captures = new List<SynthesePeriodeEleve>();
        syntheses.Setup(s => s.Ajouter(It.IsAny<SynthesePeriodeEleve>())).Callback<SynthesePeriodeEleve>(s => captures.Add(s));

        await handler.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None);

        Assert.Equal(0m, captures.Single().MoyenneGenerale);
    }

    [Fact]
    public async Task Handle_ignore_les_evaluations_non_validees()
    {
        var ctx = Contexte();
        var eleve = Guid.NewGuid();
        var matiere = Guid.NewGuid();

        // Evaluation restée en Brouillon (jamais Soumise/Validée)
        var evaluation = new Evaluation(ctx.EtablissementId, ctx.PeriodeId, ctx.ClasseId, matiere, Guid.NewGuid(), Guid.NewGuid(), "Devoir 1", DateTime.UtcNow, noteMaximale: 20);

        var notes = new List<Note> { new(ctx.EtablissementId, evaluation.Id, eleve, valeur: 18m) };
        var inscriptions = new List<Inscription> { new(ctx.EtablissementId, eleve, ctx.AnneeScolaireId, ctx.ClasseId, TypeInscription.Nouvelle) };

        var handler = CreerHandler(ctx, out var syntheses, evaluations: new List<Evaluation> { evaluation }, notes: notes, inscriptions: inscriptions);
        var captures = new List<SynthesePeriodeEleve>();
        syntheses.Setup(s => s.Ajouter(It.IsAny<SynthesePeriodeEleve>())).Callback<SynthesePeriodeEleve>(s => captures.Add(s));

        await handler.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None);

        Assert.Null(captures.Single().MoyenneGenerale);
        Assert.Null(captures.Single().Rang);
    }

    [Fact]
    public async Task Handle_refuse_un_coefficient_manquant_au_lieu_de_compter_1()
    {
        var ctx = Contexte();
        var eleve = Guid.NewGuid();
        var matiere = Guid.NewGuid();

        var evaluation = new Evaluation(ctx.EtablissementId, ctx.PeriodeId, ctx.ClasseId, matiere, Guid.NewGuid(), Guid.NewGuid(), "Devoir 1", DateTime.UtcNow, noteMaximale: 20);
        evaluation.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
        evaluation.Valider(Guid.NewGuid(), DateTime.UtcNow);

        var notes = new List<Note> { new(ctx.EtablissementId, evaluation.Id, eleve, valeur: 14m) };
        var inscriptions = new List<Inscription> { new(ctx.EtablissementId, eleve, ctx.AnneeScolaireId, ctx.ClasseId, TypeInscription.Nouvelle) };

        var handler = CreerHandler(ctx, out var syntheses, evaluations: new List<Evaluation> { evaluation }, notes: notes,
            inscriptions: inscriptions, coefficients: new List<CoefficientMatiere>());

        var erreur = await Assert.ThrowsAsync<ErreurValidationException>(() =>
            handler.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None));
        Assert.Contains("coefficient", string.Join(" ", erreur.Erreurs));
        syntheses.Verify(s => s.Ajouter(It.IsAny<SynthesePeriodeEleve>()), Times.Never);
    }

    [Fact]
    public async Task Handle_donne_le_meme_rang_aux_ex_aequo_et_saute_le_suivant()
    {
        var ctx = Contexte();
        var matiere = Guid.NewGuid();
        var evaluation = new Evaluation(ctx.EtablissementId, ctx.PeriodeId, ctx.ClasseId, matiere, Guid.NewGuid(), Guid.NewGuid(), "Devoir 1", DateTime.UtcNow, noteMaximale: 20);
        evaluation.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
        evaluation.Valider(Guid.NewGuid(), DateTime.UtcNow);

        var eleves = Enumerable.Range(0, 4).Select(_ => Guid.NewGuid()).ToList();
        var valeurs = new[] { 15m, 12.4m, 12.4m, 9m };
        var notes = eleves.Select((e, i) => new Note(ctx.EtablissementId, evaluation.Id, e, valeur: valeurs[i])).ToList();
        var inscriptions = eleves.Select(e => new Inscription(ctx.EtablissementId, e, ctx.AnneeScolaireId, ctx.ClasseId, TypeInscription.Nouvelle)).ToList();

        var handler = CreerHandler(ctx, out var syntheses, evaluations: new List<Evaluation> { evaluation }, notes: notes, inscriptions: inscriptions);
        var captures = new List<SynthesePeriodeEleve>();
        syntheses.Setup(s => s.Ajouter(It.IsAny<SynthesePeriodeEleve>())).Callback<SynthesePeriodeEleve>(s => captures.Add(s));

        await handler.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None);

        Assert.Equal(new int?[] { 1, 2, 2, 4 }, eleves.Select(e => captures.Single(c => c.EleveId == e).Rang).ToArray());
    }

    [Fact]
    public async Task Handle_ne_classe_pas_un_eleve_parti_et_ne_le_compte_pas_dans_leffectif()
    {
        var ctx = Contexte();
        var matiere = Guid.NewGuid();
        var evaluation = new Evaluation(ctx.EtablissementId, ctx.PeriodeId, ctx.ClasseId, matiere, Guid.NewGuid(), Guid.NewGuid(), "Devoir 1", DateTime.UtcNow, noteMaximale: 20);
        evaluation.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
        evaluation.Valider(Guid.NewGuid(), DateTime.UtcNow);

        var present = Guid.NewGuid();
        var parti = Guid.NewGuid();
        var notes = new List<Note>
        {
            new(ctx.EtablissementId, evaluation.Id, present, valeur: 10m),
            new(ctx.EtablissementId, evaluation.Id, parti, valeur: 18m),
        };
        var inscriptions = new[] { present, parti }
            .Select(e => new Inscription(ctx.EtablissementId, e, ctx.AnneeScolaireId, ctx.ClasseId, TypeInscription.Nouvelle)).ToList();

        var handler = CreerHandler(ctx, out var syntheses, evaluations: new List<Evaluation> { evaluation }, notes: notes,
            inscriptions: inscriptions, elevesPartis: new[] { parti });
        var captures = new List<SynthesePeriodeEleve>();
        syntheses.Setup(s => s.Ajouter(It.IsAny<SynthesePeriodeEleve>())).Callback<SynthesePeriodeEleve>(s => captures.Add(s));

        await handler.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None);

        var synthesePresent = captures.Single(c => c.EleveId == present);
        var synthesesParti = captures.Single(c => c.EleveId == parti);
        Assert.Equal(1, synthesePresent.Rang);
        Assert.Equal(1, synthesePresent.EffectifClasse);
        Assert.Null(synthesesParti.Rang);
        Assert.Equal(18m, synthesesParti.MoyenneGenerale);
    }

    [Fact]
    public async Task Handle_narrondit_pas_les_moyennes_de_matiere_avant_la_moyenne_generale()
    {
        // Bulletin réel 1 (RAPPORT.md §114.4), réduit à deux matières : Anglais 12,375 (coef 2) et Mathématiques 7,375 (coef 5).
        // Exact : (24,75 + 36,875) / 7 = 8,8036 → 8,80. Avec arrondi intermédiaire : (12,38×2 + 7,38×5) / 7 = 8,8086 → 8,81.
        var ctx = Contexte();
        var eleve = Guid.NewGuid();
        var anglais = Guid.NewGuid();
        var maths = Guid.NewGuid();
        Evaluation Eval(Guid matiere)
        {
            var e = new Evaluation(ctx.EtablissementId, ctx.PeriodeId, ctx.ClasseId, matiere, Guid.NewGuid(), Guid.NewGuid(), "Devoir", DateTime.UtcNow, noteMaximale: 20);
            e.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
            e.Valider(Guid.NewGuid(), DateTime.UtcNow);
            return e;
        }
        var a1 = Eval(anglais); var a2 = Eval(anglais); var m1 = Eval(maths); var m2 = Eval(maths);
        var notes = new List<Note>
        {
            new(ctx.EtablissementId, a1.Id, eleve, valeur: 13m), new(ctx.EtablissementId, a2.Id, eleve, valeur: 11.75m),
            new(ctx.EtablissementId, m1.Id, eleve, valeur: 8m), new(ctx.EtablissementId, m2.Id, eleve, valeur: 6.75m),
        };
        var coefficients = new List<CoefficientMatiere>
        {
            new(ctx.EtablissementId, anglais, ctx.NiveauClasseId, ctx.AnneeScolaireId, 2m),
            new(ctx.EtablissementId, maths, ctx.NiveauClasseId, ctx.AnneeScolaireId, 5m),
        };
        var inscriptions = new List<Inscription> { new(ctx.EtablissementId, eleve, ctx.AnneeScolaireId, ctx.ClasseId, TypeInscription.Nouvelle) };

        var handler = CreerHandler(ctx, out var syntheses, evaluations: new List<Evaluation> { a1, a2, m1, m2 }, notes: notes,
            coefficients: coefficients, inscriptions: inscriptions);
        var captures = new List<SynthesePeriodeEleve>();
        syntheses.Setup(s => s.Ajouter(It.IsAny<SynthesePeriodeEleve>())).Callback<SynthesePeriodeEleve>(s => captures.Add(s));

        await handler.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None);

        Assert.Equal(8.80m, captures.Single().MoyenneGenerale);
    }

    [Fact]
    public async Task Handle_donne_une_ligne_sans_moyenne_a_un_eleve_sans_note()
    {
        var ctx = Contexte();
        var eleve = Guid.NewGuid();
        var inscriptions = new List<Inscription> { new(ctx.EtablissementId, eleve, ctx.AnneeScolaireId, ctx.ClasseId, TypeInscription.Nouvelle) };

        var handler = CreerHandler(ctx, out var syntheses, inscriptions: inscriptions);
        var captures = new List<SynthesePeriodeEleve>();
        syntheses.Setup(s => s.Ajouter(It.IsAny<SynthesePeriodeEleve>())).Callback<SynthesePeriodeEleve>(s => captures.Add(s));

        await handler.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None);

        var synthese = captures.Single();
        Assert.Null(synthese.MoyenneGenerale);
        Assert.Null(synthese.Rang);
        Assert.Equal("{}", synthese.MoyennesMatieres);
        Assert.Equal(0, synthese.EffectifClasse); // l'effectif ne compte que les élèves classés (§114, F6)
    }

    [Fact]
    public async Task Handle_supprime_les_anciennes_syntheses_avant_de_regenerer()
    {
        var ctx = Contexte();
        var eleve = Guid.NewGuid();
        var inscriptions = new List<Inscription> { new(ctx.EtablissementId, eleve, ctx.AnneeScolaireId, ctx.ClasseId, TypeInscription.Nouvelle) };
        var ancienne = new SynthesePeriodeEleve(ctx.EtablissementId, eleve, ctx.PeriodeId, ctx.ClasseId, "{}", 5m, 1, 1);

        var handler = CreerHandler(ctx, out var syntheses, inscriptions: inscriptions, synthesesExistantes: new List<SynthesePeriodeEleve> { ancienne });

        await handler.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None);

        syntheses.Verify(s => s.Supprimer(ancienne), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_une_classe_sans_eleve_sans_effacer_les_syntheses()
    {
        // Élève passé dans une autre classe : la classe est vide, sa synthèse ne doit pas être effacée.
        var ctx = Contexte();
        var ancienne = new SynthesePeriodeEleve(ctx.EtablissementId, Guid.NewGuid(), ctx.PeriodeId, ctx.ClasseId, "{}", 5m, 1, 1);
        var handler = CreerHandler(ctx, out var syntheses, synthesesExistantes: new List<SynthesePeriodeEleve> { ancienne });

        var erreur = await Assert.ThrowsAsync<ErreurValidationException>(() =>
            handler.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None));

        Assert.Contains("aucun élève inscrit", string.Join(" ", erreur.Erreurs));
        syntheses.Verify(s => s.Supprimer(It.IsAny<SynthesePeriodeEleve>()), Times.Never);
    }

    [Fact]
    public async Task Handle_refuse_si_classe_introuvable()
    {
        var ctx = Contexte();
        var classes = new Mock<IClasseRepository>();
        classes.Setup(c => c.ObtenirParIdAsync(ctx.ClasseId, ctx.EtablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((Classe?)null);
        var periodes = new Mock<IPeriodeNotationRepository>();
        var inscriptionsRepo = new Mock<IInscriptionRepository>();
        var evaluationsRepo = new Mock<IEvaluationRepository>();
        var notesRepo = new Mock<INoteRepository>();
        var coefficientsRepo = new Mock<ICoefficientMatiereRepository>();
        var syntheses = new Mock<ISynthesePeriodeEleveRepository>();
        var uow = new Mock<IUnitOfWork>();

        var handler = new GenererSynthesesPeriodeHandler(
            classes.Object, periodes.Object, inscriptionsRepo.Object, evaluationsRepo.Object, notesRepo.Object,
            coefficientsRepo.Object, syntheses.Object, new Mock<IEleveRepository>().Object, new Mock<IMatiereRepository>().Object, TypesEvaluationVides(), uow.Object,
            new Mock<INiveauClasseRepository>().Object, GabaritsVides(ctx.EtablissementId));

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handler.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_periode_introuvable()
    {
        var ctx = Contexte();
        var periodes = new Mock<IPeriodeNotationRepository>();

        var classes = new Mock<IClasseRepository>();
        classes.Setup(c => c.ObtenirParIdAsync(ctx.ClasseId, ctx.EtablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Classe(ctx.EtablissementId, "6e A", ctx.NiveauClasseId, ctx.AnneeScolaireId, Cycle.College, TypeEnseignement.General));
        periodes.Setup(p => p.ObtenirParIdAsync(ctx.PeriodeId, ctx.EtablissementId, It.IsAny<CancellationToken>())).ReturnsAsync((PeriodeNotation?)null);
        var inscriptionsRepo = new Mock<IInscriptionRepository>();
        var evaluationsRepo = new Mock<IEvaluationRepository>();
        var notesRepo = new Mock<INoteRepository>();
        var coefficientsRepo = new Mock<ICoefficientMatiereRepository>();
        var syntheses = new Mock<ISynthesePeriodeEleveRepository>();
        var uow = new Mock<IUnitOfWork>();

        var handlerReel = new GenererSynthesesPeriodeHandler(
            classes.Object, periodes.Object, inscriptionsRepo.Object, evaluationsRepo.Object, notesRepo.Object,
            coefficientsRepo.Object, syntheses.Object, new Mock<IEleveRepository>().Object, new Mock<IMatiereRepository>().Object, TypesEvaluationVides(), uow.Object,
            new Mock<INiveauClasseRepository>().Object, GabaritsVides(ctx.EtablissementId));

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handlerReel.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None));
    }
}
