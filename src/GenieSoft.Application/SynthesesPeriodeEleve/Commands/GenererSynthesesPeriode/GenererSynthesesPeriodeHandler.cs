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
    private readonly INiveauClasseRepository _niveaux;
    private readonly IGabaritBulletinRepository _gabarits;
    private readonly IUnitOfWork _uow;
    private readonly IEtablissementRepository? _etablissements;
    private readonly IDecisionConseilClasseRepository? _decisions;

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
        IUnitOfWork uow,
        INiveauClasseRepository niveaux,
        IGabaritBulletinRepository gabarits,
        IEtablissementRepository? etablissements = null,
        IDecisionConseilClasseRepository? decisions = null)
    {
        _etablissements = etablissements;
        _decisions = decisions;
        _niveaux = niveaux;
        _gabarits = gabarits;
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
        // Classe vide (élèves passés ailleurs) : refusée avant la suppression plus bas, qui effacerait leurs synthèses sans rien recréer.
        if (roster.Count == 0)
            throw new ErreurValidationException(new[] { $"La classe {classe.Nom} n'a aucun élève inscrit : il n'y a aucun bulletin à générer." });

        // Coefficient par (Matiere, NiveauClasse, AnneeScolaire) de cette classe : une matière figure au calcul dès qu'elle
        // a un coefficient ou une évaluation ; un coefficient manquant n'est jamais remplacé par 1 (RAPPORT.md §114, F5).
        var coefficientsParMatiere = (await _coefficients.ObtenirTousAsync(request.EtablissementId, ct))
            .Where(c => c.NiveauClasseId == classe.NiveauClasseId && c.AnneeScolaireId == classe.AnneeScolaireId)
            .ToDictionary(c => c.MatiereId, c => c.Coefficient);

        // Seules les évaluations Validée entrent dans le calcul (règle validée par l'utilisateur) ; une évaluation annulée et une note
        // neutralisée restent visibles mais ne comptent pas (RAPPORT.md §120). Celles d'une autre classe suivent l'élève changé de
        // classe (RAPPORT.md §224, même règle que le poste).
        var notesValides = (await _notes.ObtenirToutesAsync(request.EtablissementId, ct)).Where(n => !n.Neutralisee).ToList();
        var elevesNotesParEvaluation = notesValides.ToLookup(n => n.EvaluationId, n => n.EleveId);
        var (matieresClasse, elevesClasse) = (coefficientsParMatiere.Keys.ToHashSet(), roster.ToHashSet());
        var evaluationsValidees = (await _evaluations.ObtenirToutesAsync(request.EtablissementId, ct))
            .Where(e => e.PeriodeId == request.PeriodeId && e.Statut == StatutEvaluation.Validee && !e.Annulee
                && MoteurBulletin.EvaluationRetenue(e.ClasseId, e.MatiereId, elevesNotesParEvaluation[e.Id], request.ClasseId, matieresClasse, elevesClasse))
            .ToList();
        var idsEvaluations = evaluationsValidees.Select(e => e.Id).ToHashSet();
        var notesPertinentes = notesValides.Where(n => idsEvaluations.Contains(n.EvaluationId)).ToList();
        var matieresParId = (await _matieres.ObtenirToutesAsync(request.EtablissementId, ct)).ToDictionary(m => m.Id);
        var typesParId = (await _typesEvaluation.ObtenirTousAsync(request.EtablissementId, ct)).ToDictionary(t => t.Id);

        // Élèves encore inscrits (fiche active) : seuls eux sont classés et comptés dans l'effectif (RAPPORT.md §114, F6).
        // Un élève parti garde sa synthèse (ses notes existent), mais sans rang.
        var elevesActifs = (await _eleves.ObtenirTousAsync(request.EtablissementId, ct))
            .Where(e => e.Actif)
            .Select(e => e.Id)
            .ToHashSet();

        // Moteur unique du Domaine (RAPPORT.md §116) : le même calcul que l'aperçu du bulletin sur le poste — moyenne de
        // matière = moyenne des composantes du modèle du niveau (par défaut « Collège / lycée » : notes de classe,
        // composition), calcul exact, arrondi seulement à l'enregistrement, rangs ex aequo. Catégories et natures
        // enregistrées (ClassementProvisoire ne déduit que ce qui reste « à préciser »).
        var niveau = await _niveaux.ObtenirParIdAsync(classe.NiveauClasseId, request.EtablissementId, ct);
        var modeles = await _gabarits.ObtenirTousAsync(request.EtablissementId, ct);
        var modele = ChoixModeleBulletin.Resoudre(
            niveau?.ModeleBulletinId, request.EtablissementId,
            modeles.Select(g => new ModeleCandidat(g.Id, g.Famille, g.Version, g.Systeme, g.EtablissementId, g.ParDefaut, g.Archive, g.DefinitionTypee)));
        var matieresCalcul = coefficientsParMatiere.Keys
            .Concat(evaluationsValidees.Select(e => e.MatiereId))
            .Distinct()
            .Select(id =>
            {
                matieresParId.TryGetValue(id, out var matiere);
                var nom = matiere?.Nom ?? "Matière supprimée";
                return new MatiereCalcul(
                    id, nom, ClassementProvisoire.Nature(matiere?.Nature ?? NatureMatiere.Normale, nom),
                    coefficientsParMatiere.TryGetValue(id, out var c) ? c : null, matiere?.OrdreBulletin ?? 0, matiere?.GroupeBulletin);
            })
            .ToList();
        var evaluationsCalcul = evaluationsValidees
            .Select(e =>
            {
                typesParId.TryGetValue(e.TypeEvaluationId, out var type);
                return new EvaluationCalcul(
                    e.Id, e.MatiereId, e.Nom, ClassementProvisoire.Categorie(type?.Categorie ?? CategorieEvaluation.Autre, type?.Code, type?.Libelle),
                    e.NoteMaximale, e.Coefficient);
            })
            .ToList();
        // Conduite par défaut (spec 2026-11-06) : mêmes entrées que l'aperçu du poste, donc même chiffre.
        var etablissement = _etablissements is null ? null : await _etablissements.ObtenirParIdAsync(request.EtablissementId, ct);
        var noteConduiteParDefaut = etablissement?.NoteConduiteParDefaut;
        IReadOnlyDictionary<Guid, decimal>? notesConduiteConseil = null;
        if (noteConduiteParDefaut is not null && _decisions is not null)
        {
            notesConduiteConseil = (await _decisions.ObtenirParClassePeriodeAsync(request.EtablissementId, request.ClasseId, request.PeriodeId, ct))
                .GroupBy(d => d.EleveId)
                .Select(g => g.OrderByDescending(d => d.DateModification ?? d.DateCreation).First())
                .Where(d => d.NoteConduite.HasValue)
                .ToDictionary(d => d.EleveId, d => d.NoteConduite!.Value);
        }

        var resultat = MoteurBulletin.Calculer(new EntreeCalculBulletin(
            modele.Definition.Calcul,
            roster.Select(id => new EleveCalcul(id, elevesActifs.Contains(id))).ToList(),
            matieresCalcul,
            evaluationsCalcul,
            notesPertinentes.Select(n => new NoteCalcul(n.EleveId, n.EvaluationId, n.Valeur, n.Absent)).ToList(),
            noteConduiteParDefaut,
            notesConduiteConseil,
            etablissement?.CoefficientConduite));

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
