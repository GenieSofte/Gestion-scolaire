using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.Services;

/// <summary>Assiduité d'un élève sur la période, tirée du module Présences : absences, dont justifiées, et retards
/// (nombre d'appels où l'élève a été marqué ainsi).</summary>
public sealed record AssiduiteEleve(int Absences, int AbsencesJustifiees, int Retards)
{
    public static readonly AssiduiteEleve Aucune = new(0, 0, 0);
}

/// <summary>Calcul d'une classe pour une période, fait SUR LE POSTE par le moteur unique du Domaine (RAPPORT.md §116) :
/// hors ligne compris, et exactement le même calcul que le serveur (<c>GenererSynthesesPeriodeHandler</c>).
/// <paramref name="NumeroPeriode"/> / <paramref name="NombrePeriodes"/> : place de la période dans son année (1 / 2…).
/// <paramref name="MoyennesAnnuelles"/> : remplie seulement à la dernière période de l'année.
/// <paramref name="MatieresEvaluees"/> : matières ayant au moins une évaluation retenue pour la période.
/// <paramref name="GabaritId"/> : la version du modèle qui a servi (null = modèle intégré au programme) ;
/// <paramref name="VersionModele"/> : son numéro, écrit au pied du bulletin ;
/// <paramref name="MoyennesPeriodes"/> : à la dernière période, les moyennes générales de chaque période de l'année, dans l'ordre
/// (la formule de la moyenne annuelle les détaille) ;
/// <paramref name="Conseil"/> : ce que le conseil de classe a décidé, par élève (RAPPORT.md §121) — un élève absent de la liste n'a pas encore été
/// vu par le conseil, le bulletin montre alors les propositions du moteur ;
/// <paramref name="Appreciations"/> : les appréciations des enseignants, par (élève, matière) — à défaut, le bulletin montre la suggestion du modèle.</summary>
public sealed record ApercuBulletinClasse(
    DefinitionModeleBulletin Modele,
    ResultatCalculBulletin Resultat,
    int NumeroPeriode,
    int NombrePeriodes,
    IReadOnlyDictionary<Guid, decimal?> MoyennesAnnuelles,
    IReadOnlyDictionary<Guid, AssiduiteEleve> Assiduite,
    IReadOnlySet<Guid> Redoublants,
    IReadOnlySet<Guid> MatieresEvaluees,
    Guid? GabaritId = null,
    int VersionModele = 1,
    IReadOnlyDictionary<Guid, IReadOnlyList<decimal?>>? MoyennesPeriodes = null,
    IReadOnlyDictionary<Guid, DecisionConseilApiDto>? Conseil = null,
    IReadOnlyDictionary<(Guid EleveId, Guid MatiereId), string>? Appreciations = null)
{
    public bool EstDernierePeriode => NumeroPeriode > 0 && NumeroPeriode == NombrePeriodes;
}

/// <summary>Le calcul ne peut pas se faire (classe ou période absente du poste) ; le message est rédigé pour l'utilisateur.</summary>
public sealed class ApercuBulletinImpossibleException(string message) : Exception(message);

/// <summary>Calcule l'aperçu des bulletins d'une classe pour une période.</summary>
public interface IServiceApercuBulletin
{
    /// <exception cref="ApercuBulletinImpossibleException">La classe ou la période n'existe pas sur ce poste.</exception>
    /// <param name="matiereId">Travail 21 : une seule matière (vue d'ensemble de l'écran Notes) ; son coefficient vide n'empêche pas le calcul
    /// de sa moyenne (1 par défaut, il ne change pas la moyenne de la matière).</param>
    /// <param name="inclureNonValidees">Moyenne PROVISOIRE : compte aussi les évaluations en brouillon ou soumises (jamais les annulées).</param>
    Task<ApercuBulletinClasse> CalculerAsync(Guid classeId, Guid periodeId, CancellationToken ct, Guid? matiereId = null, bool inclureNonValidees = false);
}

/// <summary>
/// Rassemble les données de la classe sur le poste et les passe au moteur du Domaine (RAPPORT.md §116) :
/// <list type="bullet">
/// <item>modèle du niveau de la classe (<see cref="ChoixModeleBulletin"/>), sinon celui de l'établissement, sinon celui de
/// GénieSchool ;</item>
/// <item>seules les évaluations verrouillées comptent, comme sur le serveur ;</item>
/// <item>catégorie des types et nature des matières telles qu'enregistrées (<see cref="ClassementProvisoire"/> ne déduit que
/// ce qui reste « à préciser ») ;</item>
/// <item>élève classé = inscrit dans la classe avec une fiche active (un élève parti garde ses moyennes, sans rang) ;</item>
/// <item>redoublant = inscrit une année précédente dans une classe du même niveau.</item>
/// </list>
/// </summary>
public sealed class ServiceApercuBulletin : IServiceApercuBulletin
{
    private readonly IClasseRepository _classes;
    private readonly IPeriodeNotationRepository _periodes;
    private readonly IAnneeScolaireRepository _annees;
    private readonly IInscriptionRepository _inscriptions;
    private readonly IEleveRepository _eleves;
    private readonly IMatiereRepository _matieres;
    private readonly ICoefficientMatiereRepository _coefficients;
    private readonly IEvaluationRepository _evaluations;
    private readonly ITypeEvaluationRepository _types;
    private readonly INoteRepository _notes;
    private readonly IPresenceRepository _presences;
    private readonly INiveauClasseRepository _niveaux;
    private readonly IGabaritBulletinRepository _gabarits;
    private readonly IConseilClasseRepository _conseil;
    private readonly IEtablissementRepository? _etablissement;

    public ServiceApercuBulletin(
        IClasseRepository classes, IPeriodeNotationRepository periodes, IAnneeScolaireRepository annees,
        IInscriptionRepository inscriptions, IEleveRepository eleves, IMatiereRepository matieres,
        ICoefficientMatiereRepository coefficients, IEvaluationRepository evaluations, ITypeEvaluationRepository types,
        INoteRepository notes, IPresenceRepository presences, INiveauClasseRepository niveaux, IGabaritBulletinRepository gabarits,
        IConseilClasseRepository conseil, IEtablissementRepository? etablissement = null)
    {
        _conseil = conseil;
        _etablissement = etablissement;
        _classes = classes;
        _periodes = periodes;
        _annees = annees;
        _inscriptions = inscriptions;
        _eleves = eleves;
        _matieres = matieres;
        _coefficients = coefficients;
        _evaluations = evaluations;
        _types = types;
        _notes = notes;
        _presences = presences;
        _niveaux = niveaux;
        _gabarits = gabarits;
    }

    public async Task<ApercuBulletinClasse> CalculerAsync(Guid classeId, Guid periodeId, CancellationToken ct, Guid? matiereId = null, bool inclureNonValidees = false)
    {
        var tacheClasses = _classes.ObtenirClassesAsync(ct);
        var tachePeriodes = _periodes.ObtenirPeriodesNotationAsync(ct);
        var tacheAnnees = _annees.ObtenirAnneesScolairesAsync(ct);
        var tacheInscriptions = _inscriptions.ObtenirInscriptionsAsync(ct);
        var tacheEleves = _eleves.ObtenirElevesAsync(ct);
        var tacheMatieres = _matieres.ObtenirMatieresAsync(ct);
        var tacheCoefficients = _coefficients.ObtenirCoefficientsAsync(ct);
        var tacheEvaluations = _evaluations.ObtenirEvaluationsAsync(ct);
        var tacheTypes = _types.ObtenirTypesEvaluationAsync(ct);
        var tacheNotes = _notes.ObtenirNotesAsync(ct);
        var tachePresences = _presences.ObtenirPresencesAsync(ct);
        var tacheNiveaux = _niveaux.ObtenirNiveauxClassesAsync(ct);
        var tacheGabarits = _gabarits.ObtenirGabaritsBulletinAsync(ct);
        var tacheConseil = _conseil.ObtenirDecisionsAsync(classeId, periodeId, ct);
        var tacheAppreciations = _conseil.ObtenirAppreciationsAsync(periodeId, ct);
        await Task.WhenAll(tacheClasses, tachePeriodes, tacheAnnees, tacheInscriptions, tacheEleves, tacheMatieres,
            tacheCoefficients, tacheEvaluations, tacheTypes, tacheNotes, tachePresences, tacheNiveaux, tacheGabarits,
            tacheConseil, tacheAppreciations);

        var classes = tacheClasses.Result;
        var classe = classes.FirstOrDefault(c => c.Id == classeId)
            ?? throw new ApercuBulletinImpossibleException("La classe de ce bulletin est introuvable sur ce poste. Synchronisez, puis réessayez.");
        var periodes = tachePeriodes.Result;
        var periode = periodes.FirstOrDefault(p => p.Id == periodeId)
            ?? throw new ApercuBulletinImpossibleException("La période de ce bulletin est introuvable sur ce poste. Synchronisez, puis réessayez.");

        var familleDuNiveau = tacheNiveaux.Result.FirstOrDefault(n => n.Id == classe.NiveauClasseId)?.ModeleBulletinId;
        var choix = ChoixModeleBulletin.Resoudre(
            familleDuNiveau,
            ConfigurationClient.Actuelle.EtablissementId,
            tacheGabarits.Result.Select(g => new ModeleCandidat(
                g.Id, g.Famille, g.Version, g.Systeme, g.EtablissementId, g.ParDefaut, g.Archive, g.DefinitionTypee)));
        var modele = choix.Definition;

        // Conduite par défaut (spec 2026-11-06) : mêmes entrées que les synthèses du serveur.
        var etablissement = _etablissement is null ? null : await _etablissement.ObtenirEtablissementAsync(ct);
        var noteConduiteParDefaut = etablissement?.NoteConduiteParDefaut;

        async Task<IReadOnlyDictionary<Guid, decimal>?> NotesConduite(Guid idPeriode)
        {
            if (noteConduiteParDefaut is null)
                return null;

            var decisions = idPeriode == periodeId ? tacheConseil.Result : await _conseil.ObtenirDecisionsAsync(classeId, idPeriode, ct);
            return decisions.Where(d => d.NoteConduite.HasValue).GroupBy(d => d.EleveId).ToDictionary(g => g.Key, g => g.First().NoteConduite!.Value);
        }
        var inscriptions = tacheInscriptions.Result;
        var roster = inscriptions.Where(i => i.ClasseId == classeId).Select(i => i.EleveId).Distinct().ToList();
        var elevesParId = tacheEleves.Result.GroupBy(e => e.Id).ToDictionary(g => g.Key, g => g.First());
        var elevesCalcul = roster
            .Select(id => new EleveCalcul(id, elevesParId.TryGetValue(id, out var e) && e.Actif, e?.Sexe))
            .ToList();

        var coefficients = tacheCoefficients.Result
            .Where(c => c.NiveauClasseId == classe.NiveauClasseId && c.AnneeScolaireId == classe.AnneeScolaireId)
            .GroupBy(c => c.MatiereId)
            .ToDictionary(g => g.Key, g => g.First().Coefficient);
        var matieresParId = tacheMatieres.Result.GroupBy(m => m.Id).ToDictionary(g => g.Key, g => g.First());
        var typesParId = tacheTypes.Result.GroupBy(t => t.Id).ToDictionary(g => g.Key, g => g.First());
        var notesParEvaluation = tacheNotes.Result.ToLookup(n => n.EvaluationId);
        var (matieresClasse, elevesClasse) = (coefficients.Keys.ToHashSet(), roster.ToHashSet());

        List<EvaluationApiDto> EvaluationsRetenues(Guid idPeriode) => tacheEvaluations.Result
            .Where(e => e.PeriodeId == idPeriode && (inclureNonValidees || e.Statut == StatutEvaluationApi.Validee) && !e.Annulee
                && (matiereId is null || e.MatiereId == matiereId)
                && MoteurBulletin.EvaluationRetenue(e.ClasseId, e.MatiereId, notesParEvaluation[e.Id].Where(n => !n.Neutralisee).Select(n => n.EleveId),
                    classeId, matieresClasse, elevesClasse))
            .ToList();

        ResultatCalculBulletin Calculer(Guid idPeriode, IReadOnlyDictionary<Guid, decimal>? notesConduite)
        {
            var evaluations = EvaluationsRetenues(idPeriode);
            var matieres = (matiereId is { } seule ? new[] { seule } : coefficients.Keys.Concat(evaluations.Select(e => e.MatiereId)))
                .Distinct()
                .Select(id =>
                {
                    matieresParId.TryGetValue(id, out var matiere);
                    var nom = matiere?.Nom ?? "Matière supprimée";
                    return new MatiereCalcul(
                        id, nom, ClassementProvisoire.Nature(matiere?.Nature ?? NatureMatiere.Normale, nom),
                        coefficients.TryGetValue(id, out var c) ? c : matiereId is null ? null : 1m, matiere?.OrdreBulletin ?? 0, matiere?.GroupeBulletin);
                })
                .ToList();
            var evaluationsCalcul = evaluations
                .Select(e =>
                {
                    typesParId.TryGetValue(e.TypeEvaluationId, out var type);
                    // §224 suite : une note venue de l'ancienne classe de l'élève dit d'où elle vient (détail de l'écran Notes).
                    return new EvaluationCalcul(
                        e.Id, e.MatiereId, e.ClasseId == classeId ? e.Nom : $"{e.Nom} ({classes.FirstOrDefault(c => c.Id == e.ClasseId)?.Nom ?? "autre classe"})",
                        ClassementProvisoire.Categorie(type?.Categorie ?? CategorieEvaluation.Autre, type?.Code, type?.Libelle),
                        e.NoteMaximale, e.Coefficient);
                })
                .ToList();
            var notes = evaluations
                .SelectMany(e => notesParEvaluation[e.Id])
                .Where(n => !n.Neutralisee)
                .Select(n => new NoteCalcul(n.EleveId, n.EvaluationId, n.Valeur, n.Absent))
                .ToList();
            return MoteurBulletin.Calculer(new EntreeCalculBulletin(modele.Calcul, elevesCalcul, matieres, evaluationsCalcul, notes, noteConduiteParDefaut, notesConduite,
                etablissement?.CoefficientConduite));
        }

        var resultat = Calculer(periodeId, await NotesConduite(periodeId));

        var periodesAnnee = periodes.Where(p => p.AnneeScolaireId == periode.AnneeScolaireId).OrderBy(p => p.DateDebut).ToList();
        var numeroPeriode = periodesAnnee.FindIndex(p => p.Id == periodeId) + 1;
        var moyennesAnnuelles = new Dictionary<Guid, decimal?>();
        var moyennesPeriodes = new Dictionary<Guid, IReadOnlyList<decimal?>>();
        if (matiereId is null && resultat.EstCalculable && numeroPeriode > 0 && numeroPeriode == periodesAnnee.Count
            && modele.Calcul.MoyenneAnnuelle != ModeMoyenneAnnuelle.Aucune)
        {
            var resultatsAnnee = new List<ResultatCalculBulletin>();
            foreach (var p in periodesAnnee)
            {
                resultatsAnnee.Add(p.Id == periodeId ? resultat : Calculer(p.Id, await NotesConduite(p.Id)));
            }

            foreach (var eleve in resultat.Eleves)
            {
                var parPeriode = resultatsAnnee.Select(r => r.Eleve(eleve.EleveId)?.MoyenneGenerale).ToList();
                moyennesPeriodes[eleve.EleveId] = parPeriode;
                moyennesAnnuelles[eleve.EleveId] = MoteurBulletin.CalculerMoyenneAnnuelle(modele.Calcul, parPeriode);
            }
        }

        var debut = periode.DateDebut.Date;
        var fin = periode.DateFin.Date;
        var assiduite = tachePresences.Result
            .Where(p => p.ClasseId == classeId && p.Date.Date >= debut && p.Date.Date <= fin)
            .GroupBy(p => p.EleveId)
            .ToDictionary(g => g.Key, g => new AssiduiteEleve(
                g.Count(p => p.Statut == StatutPresenceApi.Absent),
                g.Count(p => p.Statut == StatutPresenceApi.Absent && p.JustificationStatut == StatutJustificationApi.Justifiee),
                g.Count(p => p.Statut == StatutPresenceApi.Retard)));

        var classesParId = classes.ToDictionary(c => c.Id);
        var anneesParId = tacheAnnees.Result.ToDictionary(a => a.Id);
        anneesParId.TryGetValue(classe.AnneeScolaireId, out var anneeCourante);
        var redoublants = roster
            .Where(id => inscriptions.Any(i =>
                i.EleveId == id
                && i.AnneeScolaireId != classe.AnneeScolaireId
                && classesParId.TryGetValue(i.ClasseId, out var autre) && autre.NiveauClasseId == classe.NiveauClasseId
                && (anneeCourante is null || !anneesParId.TryGetValue(i.AnneeScolaireId, out var annee) || annee.DateDebut < anneeCourante.DateDebut)))
            .ToHashSet();

        var matieresEvaluees = EvaluationsRetenues(periodeId).Select(e => e.MatiereId).ToHashSet();

        return new ApercuBulletinClasse(
            modele, resultat, numeroPeriode, periodesAnnee.Count, moyennesAnnuelles, assiduite, redoublants, matieresEvaluees,
            choix.GabaritId, choix.Version, moyennesPeriodes,
            tacheConseil.Result.GroupBy(d => d.EleveId).ToDictionary(g => g.Key, g => g.First()),
            tacheAppreciations.Result
                .Where(a => !string.IsNullOrWhiteSpace(a.Texte))
                .GroupBy(a => (a.EleveId, a.MatiereId))
                .ToDictionary(g => g.Key, g => g.First().Texte));
    }
}
