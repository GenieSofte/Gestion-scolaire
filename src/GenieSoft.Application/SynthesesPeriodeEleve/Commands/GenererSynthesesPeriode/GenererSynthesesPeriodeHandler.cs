using System.Text.Json;
using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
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
    private readonly IEleveRepository _eleves;
    private readonly IMatiereRepository _matieres;
    private readonly ITypeEvaluationRepository _typesEvaluation;
    private readonly IUnitOfWork _uow;

    public GenererSynthesesPeriodeHandler(
        IClasseRepository classes,
        IPeriodeNotationRepository periodes,
        IInscriptionRepository inscriptions,
        IEvaluationRepository evaluations,
        INoteRepository notes,
        ICoefficientMatiereRepository coefficients,
        ISynthesePeriodeEleveRepository syntheses,
        IEleveRepository eleves,
        IMatiereRepository matieres,
        ITypeEvaluationRepository typesEvaluation,
        IUnitOfWork uow)
    {
        _classes = classes;
        _periodes = periodes;
        _inscriptions = inscriptions;
        _evaluations = evaluations;
        _notes = notes;
        _coefficients = coefficients;
        _syntheses = syntheses;
        _eleves = eleves;
        _matieres = matieres;
        _typesEvaluation = typesEvaluation;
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
        var idsEvaluations = evaluationsValidees.Select(e => e.Id).ToHashSet();
        var notesPertinentes = (await _notes.ObtenirToutesAsync(request.EtablissementId, ct))
            .Where(n => idsEvaluations.Contains(n.EvaluationId))
            .ToList();

        // Coefficient par (Matiere, NiveauClasse, AnneeScolaire) de cette classe : une matière figure au calcul dès qu'elle
        // a un coefficient ou une évaluation ; un coefficient manquant n'est jamais remplacé par 1 (RAPPORT.md §114, F5).
        var coefficientsParMatiere = (await _coefficients.ObtenirTousAsync(request.EtablissementId, ct))
            .Where(c => c.NiveauClasseId == classe.NiveauClasseId && c.AnneeScolaireId == classe.AnneeScolaireId)
            .ToDictionary(c => c.MatiereId, c => c.Coefficient);
        var nomsMatieres = (await _matieres.ObtenirToutesAsync(request.EtablissementId, ct)).ToDictionary(m => m.Id, m => m.Nom);
        var typesParId = (await _typesEvaluation.ObtenirTousAsync(request.EtablissementId, ct)).ToDictionary(t => t.Id);

        // Élèves encore inscrits (fiche active) : seuls eux sont classés et comptés dans l'effectif (RAPPORT.md §114, F6).
        // Un élève parti garde sa synthèse (ses notes existent), mais sans rang.
        var elevesActifs = (await _eleves.ObtenirTousAsync(request.EtablissementId, ct))
            .Where(e => e.Actif)
            .Select(e => e.Id)
            .ToHashSet();

        // Moteur unique du Domaine (RAPPORT.md §116) : le même calcul que l'aperçu du bulletin sur le poste — moyenne de
        // matière = moyenne des composantes du modèle « Collège / lycée » (notes de classe, composition), calcul exact,
        // arrondi seulement à l'enregistrement, rangs ex aequo. Catégories et natures déduites (ClassementProvisoire)
        // jusqu'à leur enregistrement au lot 2.
        var matieresCalcul = coefficientsParMatiere.Keys
            .Concat(evaluationsValidees.Select(e => e.MatiereId))
            .Distinct()
            .Select(id =>
            {
                var nom = nomsMatieres.TryGetValue(id, out var n) ? n : "Matière supprimée";
                return new MatiereCalcul(id, nom, ClassementProvisoire.Nature(nom), coefficientsParMatiere.TryGetValue(id, out var c) ? c : null);
            })
            .ToList();
        var evaluationsCalcul = evaluationsValidees
            .Select(e =>
            {
                typesParId.TryGetValue(e.TypeEvaluationId, out var type);
                return new EvaluationCalcul(
                    e.Id, e.MatiereId, e.Nom, ClassementProvisoire.Categorie(type?.Code, type?.Libelle), e.NoteMaximale, e.Coefficient);
            })
            .ToList();
        var resultat = MoteurBulletin.Calculer(new EntreeCalculBulletin(
            ModelesBulletinPrets.CollegeLycee.Calcul,
            roster.Select(id => new EleveCalcul(id, elevesActifs.Contains(id))).ToList(),
            matieresCalcul,
            evaluationsCalcul,
            notesPertinentes.Select(n => new NoteCalcul(n.EleveId, n.EvaluationId, n.Valeur, n.Absent)).ToList()));

        if (!resultat.EstCalculable)
        {
            var noms = resultat.MatieresSansCoefficient.Select(n => $"« {n} »");
            throw new ErreurValidationException(new[]
            {
                $"Le coefficient n'est pas défini pour le niveau de cette classe : {string.Join(", ", noms)}. "
                + "Renseignez-le dans les coefficients des matières, puis relancez le calcul."
            });
        }

        // Régénération idempotente : on supprime toute synthèse existante pour cette (ClasseId, PeriodeId) (règle 9)
        var anciennesSyntheses = (await _syntheses.ObtenirTousAsync(request.EtablissementId, ct))
            .Where(s => s.ClasseId == request.ClasseId && s.PeriodeId == request.PeriodeId)
            .ToList();
        foreach (var ancienne in anciennesSyntheses)
            _syntheses.Supprimer(ancienne);

        foreach (var eleve in resultat.Eleves)
        {
            var moyennesJson = JsonSerializer.Serialize(eleve.Lignes
                .Where(l => l.Moyenne.HasValue)
                .ToDictionary(l => l.MatiereId, l => ReglesClassement.Arrondir(l.Moyenne!.Value)));
            var moyenneGenerale = eleve.MoyenneGenerale is { } mg ? ReglesClassement.Arrondir(mg) : (decimal?)null;
            var synthese = new SynthesePeriodeEleve(
                request.EtablissementId, eleve.EleveId, request.PeriodeId, request.ClasseId,
                moyennesJson, moyenneGenerale, eleve.Rang?.Valeur, resultat.Effectif);

            _syntheses.Ajouter(synthese);
        }

        await _uow.EnregistrerAsync(ct);

        return Unit.Value;
    }
}
