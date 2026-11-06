using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Ce que le conseil de classe a décidé pour un élève (RAPPORT.md §121). <paramref name="MotifEcart"/> : pourquoi la distinction ou la décision
/// retenues diffèrent de la proposition automatique.</summary>
public sealed record DecisionConseilApiDto(
    Guid Id, Guid EleveId, Guid ClasseId, Guid PeriodeId,
    string? Conduite, string? Travail, string? Distinction, string? Decision, string? AppreciationGenerale, string? MotifEcart,
    decimal? NoteConduite = null, string? MotifConduite = null);

/// <summary>L'appréciation d'un enseignant sur un élève dans sa matière, pour une période (RAPPORT.md §121).</summary>
public sealed record AppreciationMatiereApiDto(Guid Id, Guid EleveId, Guid MatiereId, Guid PeriodeId, string Texte);

/// <summary>Les choix du conseil pour un élève, tels que saisis à l'écran.</summary>
public sealed record DecisionConseilSaisie(
    Guid EleveId, string? Conduite, string? Travail, string? Distinction, string? Decision, string? AppreciationGenerale, string? MotifEcart,
    decimal? NoteConduite = null, string? MotifConduite = null);

/// <summary>L'appréciation saisie pour un élève ; un texte vide efface l'appréciation (la suggestion du modèle reprend sa place sur le bulletin).</summary>
public sealed record AppreciationSaisie(Guid EleveId, string? Texte);

/// <summary>Le conseil de classe et les appréciations de matière (RAPPORT.md §121, lot 4 du §114.9). Ces gestes se font sur le poste (SQLite local,
/// synchronisé comme le reste) : il n'y a pas d'équivalent HTTP. La consultation est ouverte à tout utilisateur connecté ; l'enregistrement est gardé par
/// les droits décrits sur chaque méthode.</summary>
public interface IConseilClasseRepository
{
    /// <summary>Les choix enregistrés pour la classe et la période : une ligne par élève au plus (la plus récente si deux postes en ont créé une chacun).</summary>
    Task<IReadOnlyList<DecisionConseilApiDto>> ObtenirDecisionsAsync(Guid classeId, Guid periodeId, CancellationToken ct);

    /// <summary>Les appréciations de toutes les matières pour la période : une ligne par (élève, matière) au plus.</summary>
    Task<IReadOnlyList<AppreciationMatiereApiDto>> ObtenirAppreciationsAsync(Guid periodeId, CancellationToken ct);

    /// <summary>Sanctions non annulées de chaque élève de la classe sur les dates de la période (spec 2026-11-06), affichées au conseil de classe.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CompterSanctionsAsync(Guid classeId, Guid periodeId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<Guid, int>>(new Dictionary<Guid, int>());

    /// <summary>Enregistre les choix du conseil (créés ou remplacés, un par élève) et trace chaque changement au Journal d'audit. Droit de générer les bulletins.</summary>
    Task EnregistrerDecisionsAsync(Guid classeId, Guid periodeId, IReadOnlyList<DecisionConseilSaisie> decisions, CancellationToken ct);

    /// <summary>Enregistre les appréciations d'une matière pour une période (créées, remplacées ou effacées) et trace chaque changement. Droit de saisir des notes.</summary>
    Task EnregistrerAppreciationsAsync(Guid matiereId, Guid periodeId, IReadOnlyList<AppreciationSaisie> appreciations, CancellationToken ct);
}
