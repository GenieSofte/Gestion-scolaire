using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Lecture de la Fiche Enseignant et du Tableau de bord enseignant PAR ENSEIGNANT (RAPPORT.md §108). Avant, chaque ouverture lisait toutes les affectations, matières et classes de
/// l'établissement (et le tableau de bord toutes les présences, évaluations, inscriptions et créneaux) puis filtrait en mémoire, toutes années confondues ; désormais chaque section
/// n'interroge que les lignes de l'enseignant consulté, pour l'année demandée, et chacune peut échouer sans entraîner les autres.
/// La consultation n'exige aucune permission particulière : tout utilisateur connecté lit la fiche (décision de l'utilisateur, 2026-10-15). Lecture seule : aucune méthode n'écrit.</summary>
public interface IServiceFicheEnseignant
{
    /// <summary>Identité à jour (null si l'enseignant n'existe pas dans l'établissement du poste) : la fiche la relit à chaque ouverture et après chaque modification.</summary>
    Task<IdentiteEnseignant?> ObtenirIdentiteAsync(Guid enseignantId, CancellationToken ct);

    /// <summary>Matières que l'enseignant est qualifié pour enseigner, par ordre alphabétique.</summary>
    Task<IReadOnlyList<MatiereEnseignee>> ObtenirMatieresEnseigneesAsync(Guid enseignantId, CancellationToken ct);

    /// <summary>Années scolaires de l'établissement, de la plus récente à la plus ancienne.</summary>
    Task<IReadOnlyList<AnneeFiche>> ObtenirAnneesAsync(CancellationToken ct);

    /// <summary>Affectations de l'enseignant ; <paramref name="anneeId"/> null = toutes les années. Triées par année décroissante, puis classe, puis matière.</summary>
    Task<IReadOnlyList<AffectationFiche>> ObtenirAffectationsAsync(Guid enseignantId, Guid? anneeId, CancellationToken ct);

    /// <summary>Créneaux de l'emploi du temps de l'enseignant ; <paramref name="anneeId"/> null = toutes les années. Triés par jour puis heure de début.</summary>
    Task<IReadOnlyList<CreneauFiche>> ObtenirCreneauxAsync(Guid enseignantId, Guid? anneeId, CancellationToken ct);

    /// <summary>Compte, pour les années données (aucune = toutes), ce qui demande l'attention : classes dont l'enseignant est titulaire, créneaux, évaluations en brouillon, absences en attente de justification
    /// dans le délai de l'établissement (comptées à partir de <paramref name="aujourdHui"/>).</summary>
    Task<SignauxEnseignant> ObtenirSignauxAsync(Guid enseignantId, IReadOnlyCollection<Guid> anneeIds, DateTime aujourdHui, CancellationToken ct);

    /// <summary>Nom de l'établissement et délai de justification des absences.</summary>
    Task<ContexteEtablissementEnseignant> ObtenirEtablissementAsync(CancellationToken ct);
}
