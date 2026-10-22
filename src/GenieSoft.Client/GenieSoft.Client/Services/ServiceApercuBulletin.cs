using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Domain.Bulletins;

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
/// <paramref name="MatieresEvaluees"/> : matières ayant au moins une évaluation retenue pour la période.</summary>
public sealed record ApercuBulletinClasse(
    DefinitionModeleBulletin Modele,
    ResultatCalculBulletin Resultat,
    int NumeroPeriode,
    int NombrePeriodes,
    IReadOnlyDictionary<Guid, decimal?> MoyennesAnnuelles,
    IReadOnlyDictionary<Guid, AssiduiteEleve> Assiduite,
    IReadOnlySet<Guid> Redoublants,
    IReadOnlySet<Guid> MatieresEvaluees)
{
    public bool EstDernierePeriode => NumeroPeriode > 0 && NumeroPeriode == NombrePeriodes;
}

/// <summary>Le calcul ne peut pas se faire (classe ou période absente du poste) ; le message est rédigé pour l'utilisateur.</summary>
public sealed class ApercuBulletinImpossibleException(string message) : Exception(message);

/// <summary>Calcule l'aperçu des bulletins d'une classe pour une période.</summary>
public interface IServiceApercuBulletin
{
    /// <exception cref="ApercuBulletinImpossibleException">La classe ou la période n'existe pas sur ce poste.</exception>
    Task<ApercuBulletinClasse> CalculerAsync(Guid classeId, Guid periodeId, CancellationToken ct);
}

/// <summary>
/// Rassemble les données de la classe sur le poste et les passe au moteur du Domaine (RAPPORT.md §116) :
/// <list type="bullet">
/// <item>modèle « Collège / lycée » (le choix du modèle par niveau arrive au lot 2 du §114) ;</item>
/// <item>seules les évaluations verrouillées comptent, comme sur le serveur ;</item>
/// <item>catégorie des types et nature des matières déduites par <see cref="ClassementProvisoire"/> en attendant leur
/// enregistrement ;</item>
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

    public ServiceApercuBulletin(
        IClasseRepository classes, IPeriodeNotationRepository periodes, IAnneeScolaireRepository annees,
        IInscriptionRepository inscriptions, IEleveRepository eleves, IMatiereRepository matieres,
        ICoefficientMatiereRepository coefficients, IEvaluationRepository evaluations, ITypeEvaluationRepository types,
        INoteRepository notes, IPresenceRepository presences)
    {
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
    }

    public async Task<ApercuBulletinClasse> CalculerAsync(Guid classeId, Guid periodeId, CancellationToken ct)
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
        await Task.WhenAll(tacheClasses, tachePeriodes, tacheAnnees, tacheInscriptions, tacheEleves, tacheMatieres,
            tacheCoefficients, tacheEvaluations, tacheTypes, tacheNotes, tachePresences);

        var classes = tacheClasses.Result;
        var classe = classes.FirstOrDefault(c => c.Id == classeId)
            ?? throw new ApercuBulletinImpossibleException("La classe de ce bulletin est introuvable sur ce poste. Synchronisez, puis réessayez.");
        var periodes = tachePeriodes.Result;
        var periode = periodes.FirstOrDefault(p => p.Id == periodeId)
            ?? throw new ApercuBulletinImpossibleException("La période de ce bulletin est introuvable sur ce poste. Synchronisez, puis réessayez.");

        var modele = ModelesBulletinPrets.CollegeLycee;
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
        var nomsMatieres = tacheMatieres.Result.GroupBy(m => m.Id).ToDictionary(g => g.Key, g => g.First().Nom);
        var typesParId = tacheTypes.Result.GroupBy(t => t.Id).ToDictionary(g => g.Key, g => g.First());
        var notesParEvaluation = tacheNotes.Result.ToLookup(n => n.EvaluationId);

        List<EvaluationApiDto> EvaluationsRetenues(Guid idPeriode) => tacheEvaluations.Result
            .Where(e => e.ClasseId == classeId && e.PeriodeId == idPeriode && e.Statut == StatutEvaluationApi.Validee)
            .ToList();

        ResultatCalculBulletin Calculer(Guid idPeriode)
        {
            var evaluations = EvaluationsRetenues(idPeriode);
            var matieres = coefficients.Keys
                .Concat(evaluations.Select(e => e.MatiereId))
                .Distinct()
                .Select(id =>
                {
                    var nom = nomsMatieres.TryGetValue(id, out var n) ? n : "Matière supprimée";
                    return new MatiereCalcul(id, nom, ClassementProvisoire.Nature(nom), coefficients.TryGetValue(id, out var c) ? c : null);
                })
                .ToList();
            var evaluationsCalcul = evaluations
                .Select(e =>
                {
                    typesParId.TryGetValue(e.TypeEvaluationId, out var type);
                    return new EvaluationCalcul(
                        e.Id, e.MatiereId, e.Nom, ClassementProvisoire.Categorie(type?.Code, type?.Libelle), e.NoteMaximale, e.Coefficient);
                })
                .ToList();
            var notes = evaluations
                .SelectMany(e => notesParEvaluation[e.Id])
                .Select(n => new NoteCalcul(n.EleveId, n.EvaluationId, n.Valeur, n.Absent))
                .ToList();
            return MoteurBulletin.Calculer(new EntreeCalculBulletin(modele.Calcul, elevesCalcul, matieres, evaluationsCalcul, notes));
        }

        var resultat = Calculer(periodeId);

        var periodesAnnee = periodes.Where(p => p.AnneeScolaireId == periode.AnneeScolaireId).OrderBy(p => p.DateDebut).ToList();
        var numeroPeriode = periodesAnnee.FindIndex(p => p.Id == periodeId) + 1;
        var moyennesAnnuelles = new Dictionary<Guid, decimal?>();
        if (resultat.EstCalculable && numeroPeriode > 0 && numeroPeriode == periodesAnnee.Count
            && modele.Calcul.MoyenneAnnuelle != ModeMoyenneAnnuelle.Aucune)
        {
            var resultatsAnnee = periodesAnnee.Select(p => p.Id == periodeId ? resultat : Calculer(p.Id)).ToList();
            foreach (var eleve in resultat.Eleves)
            {
                moyennesAnnuelles[eleve.EleveId] = MoteurBulletin.CalculerMoyenneAnnuelle(
                    modele.Calcul, resultatsAnnee.Select(r => r.Eleve(eleve.EleveId)?.MoyenneGenerale).ToList());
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
            modele, resultat, numeroPeriode, periodesAnnee.Count, moyennesAnnuelles, assiduite, redoublants, matieresEvaluees);
    }
}
