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
        IReadOnlyList<SynthesePeriodeEleve>? synthesesExistantes = null)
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

        var coefficientsRepo = new Mock<ICoefficientMatiereRepository>();
        coefficientsRepo.Setup(c => c.ObtenirTousAsync(ctx.EtablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(coefficients ?? new List<CoefficientMatiere>());

        syntheses = new Mock<ISynthesePeriodeEleveRepository>();
        syntheses.Setup(s => s.ObtenirTousAsync(ctx.EtablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(synthesesExistantes ?? new List<SynthesePeriodeEleve>());

        var uow = new Mock<IUnitOfWork>();

        return new GenererSynthesesPeriodeHandler(
            classes.Object, periodes.Object, inscriptionsRepo.Object, evaluationsRepo.Object, notesRepo.Object,
            coefficientsRepo.Object, syntheses.Object, uow.Object);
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
    public async Task Handle_utilise_un_coefficient_par_defaut_de_1_si_aucune_correspondance()
    {
        var ctx = Contexte();
        var eleve = Guid.NewGuid();
        var matiere = Guid.NewGuid();

        var evaluation = new Evaluation(ctx.EtablissementId, ctx.PeriodeId, ctx.ClasseId, matiere, Guid.NewGuid(), Guid.NewGuid(), "Devoir 1", DateTime.UtcNow, noteMaximale: 20);
        evaluation.Soumettre(Guid.NewGuid(), DateTime.UtcNow);
        evaluation.Valider(Guid.NewGuid(), DateTime.UtcNow);

        var notes = new List<Note> { new(ctx.EtablissementId, evaluation.Id, eleve, valeur: 14m) };
        var inscriptions = new List<Inscription> { new(ctx.EtablissementId, eleve, ctx.AnneeScolaireId, ctx.ClasseId, TypeInscription.Nouvelle) };

        // Aucun CoefficientMatiere fourni -> coefficient par défaut = 1
        var handler = CreerHandler(ctx, out var syntheses, evaluations: new List<Evaluation> { evaluation }, notes: notes, inscriptions: inscriptions);
        var captures = new List<SynthesePeriodeEleve>();
        syntheses.Setup(s => s.Ajouter(It.IsAny<SynthesePeriodeEleve>())).Callback<SynthesePeriodeEleve>(s => captures.Add(s));

        await handler.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None);

        Assert.Equal(14.00m, captures.Single().MoyenneGenerale);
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
        Assert.Equal(1, synthese.EffectifClasse);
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
            coefficientsRepo.Object, syntheses.Object, uow.Object);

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
            coefficientsRepo.Object, syntheses.Object, uow.Object);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() =>
            handlerReel.Handle(new GenererSynthesesPeriodeCommand(ctx.EtablissementId, ctx.ClasseId, ctx.PeriodeId), CancellationToken.None));
    }
}
