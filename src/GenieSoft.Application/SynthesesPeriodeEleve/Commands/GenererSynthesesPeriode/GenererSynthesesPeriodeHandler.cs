using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using MediatR;

namespace GenieSoft.Application.SynthesesPeriodeEleve.Commands.GenererSynthesesPeriode;

public sealed class GenererSynthesesPeriodeHandler : IRequestHandler<GenererSynthesesPeriodeCommand, Unit>
{
    private readonly IClasseRepository _classes;
    private readonly IPeriodeNotationRepository _periodes;
    private readonly IInscriptionRepository _inscriptions;
    private readonly IEvaluationRepository _evaluations;
    private readonly INoteRepository _notes;
    private readonly ICoefficientMatiereRepository _coefficients;
    private readonly ISynthesePeriodeEleveRepository _syntheses;
    private readonly IUnitOfWork _uow;

    public GenererSynthesesPeriodeHandler(
        IClasseRepository classes,
        IPeriodeNotationRepository periodes,
        IInscriptionRepository inscriptions,
        IEvaluationRepository evaluations,
        INoteRepository notes,
        ICoefficientMatiereRepository coefficients,
        ISynthesePeriodeEleveRepository syntheses,
        IUnitOfWork uow)
    {
        _classes = classes;
        _periodes = periodes;
        _inscriptions = inscriptions;
        _evaluations = evaluations;
        _notes = notes;
        _coefficients = coefficients;
        _syntheses = syntheses;
        _uow = uow;
    }

    public async Task<Unit> Handle(GenererSynthesesPeriodeCommand request, CancellationToken ct)
    {
        var classe = await _classes.ObtenirParIdAsync(request.ClasseId, request.EtablissementId, ct);
        if (classe is null)
            throw new RessourceReferenceeIntrouvableException("classe");

        var periode = await _periodes.ObtenirParIdAsync(request.PeriodeId, request.EtablissementId, ct);
        if (periode is null)
            throw new RessourceReferenceeIntrouvableException("période de notation");

        // Roster : tous les élèves inscrits dans cette classe, quel que soit leur StatutInscription (règle 10)
        var roster = (await _inscriptions.ObtenirToutesAsync(request.EtablissementId, ct))
            .Where(i => i.ClasseId == request.ClasseId)
            .Select(i => i.EleveId)
            .Distinct()
            .ToList();

        // Seules les évaluations Validée entrent dans le calcul (règle validée par l'utilisateur)
        var evaluationsValidees = (await _evaluations.ObtenirToutesAsync(request.EtablissementId, ct))
            .Where(e => e.ClasseId == request.ClasseId && e.PeriodeId == request.PeriodeId && e.Statut == StatutEvaluation.Validee)
            .ToList();
        var evaluationsParId = evaluationsValidees.ToDictionary(e => e.Id);

        var notesPertinentes = (await _notes.ObtenirToutesAsync(request.EtablissementId, ct))
            .Where(n => evaluationsParId.ContainsKey(n.EvaluationId))
            .ToList();

        // Coefficient par (Matiere, NiveauClasse, AnneeScolaire) de cette classe ; défaut = 1 si absent (règle 5)
        var coefficientsParMatiere = (await _coefficients.ObtenirTousAsync(request.EtablissementId, ct))
            .Where(c => c.NiveauClasseId == classe.NiveauClasseId && c.AnneeScolaireId == classe.AnneeScolaireId)
            .ToDictionary(c => c.MatiereId, c => c.Coefficient);

        // Régénération idempotente : on supprime toute synthèse existante pour cette (ClasseId, PeriodeId) (règle 9)
        var anciennesSyntheses = (await _syntheses.ObtenirTousAsync(request.EtablissementId, ct))
            .Where(s => s.ClasseId == request.ClasseId && s.PeriodeId == request.PeriodeId)
            .ToList();
        foreach (var ancienne in anciennesSyntheses)
            _syntheses.Supprimer(ancienne);

        var resultats = new List<(Guid EleveId, string MoyennesJson, decimal? MoyenneGenerale)>();

        foreach (var eleveId in roster)
        {
            var notesEleve = notesPertinentes.Where(n => n.EleveId == eleveId).ToList();

            // Moyenne par matière pondérée par le coefficient de CHAQUE évaluation
            // (Evaluation.Coefficient, ex. Devoir=1/Composition=2) — corrigé le
            // 2026-09-20 : cette pondération existait dans le champ depuis le
            // début mais n'était jamais lue ici (simple moyenne arithmétique),
            // ce qui aurait produit une moyenne différente de celle affichée en
            // temps réel dans l'écran de saisie (voir NotesViewModel).
            var moyennesParMatiere = new Dictionary<Guid, decimal>();
            foreach (var groupe in notesEleve.GroupBy(n => evaluationsParId[n.EvaluationId].MatiereId))
            {
                var sommePondereeMatiere = 0m;
                var sommeCoefficientsMatiere = 0m;
                foreach (var note in groupe)
                {
                    var evaluation = evaluationsParId[note.EvaluationId];
                    var coefficientEvaluation = evaluation.Coefficient ?? 1m;

                    decimal valeurNormalisee;
                    if (note.Absent)
                    {
                        // Une note absente compte comme 0 (règle validée par l'utilisateur)
                        valeurNormalisee = 0m;
                    }
                    else if (note.Valeur.HasValue)
                    {
                        var noteMaximale = evaluation.NoteMaximale ?? 20m;
                        valeurNormalisee = note.Valeur.Value / noteMaximale * 20m;
                    }
                    else
                    {
                        continue;
                    }

                    sommePondereeMatiere += valeurNormalisee * coefficientEvaluation;
                    sommeCoefficientsMatiere += coefficientEvaluation;
                }

                if (sommeCoefficientsMatiere > 0)
                    moyennesParMatiere[groupe.Key] = Math.Round(sommePondereeMatiere / sommeCoefficientsMatiere, 2, MidpointRounding.AwayFromZero);
            }

            decimal? moyenneGenerale = null;
            if (moyennesParMatiere.Count > 0)
            {
                var sommePonderee = 0m;
                var sommeCoefficients = 0m;
                foreach (var (matiereId, moyenne) in moyennesParMatiere)
                {
                    var coefficient = coefficientsParMatiere.TryGetValue(matiereId, out var c) ? c : 1m;
                    sommePonderee += moyenne * coefficient;
                    sommeCoefficients += coefficient;
                }

                moyenneGenerale = Math.Round(sommePonderee / sommeCoefficients, 2, MidpointRounding.AwayFromZero);
            }

            var moyennesJson = JsonSerializer.Serialize(moyennesParMatiere);
            resultats.Add((eleveId, moyennesJson, moyenneGenerale));
        }

        // Classement : uniquement parmi les élèves ayant une moyenne, égalités départagées par EleveId (règle 8)
        var rangParEleve = resultats
            .Where(r => r.MoyenneGenerale.HasValue)
            .OrderByDescending(r => r.MoyenneGenerale!.Value)
            .ThenBy(r => r.EleveId)
            .Select((r, index) => (r.EleveId, Rang: index + 1))
            .ToDictionary(x => x.EleveId, x => x.Rang);

        foreach (var resultat in resultats)
        {
            var rang = rangParEleve.TryGetValue(resultat.EleveId, out var r) ? r : (int?)null;
            var synthese = new SynthesePeriodeEleve(
                request.EtablissementId, resultat.EleveId, request.PeriodeId, request.ClasseId,
                resultat.MoyennesJson, resultat.MoyenneGenerale, rang, roster.Count);

            _syntheses.Ajouter(synthese);
        }

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
