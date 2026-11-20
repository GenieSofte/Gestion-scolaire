using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Lecture de la Fiche Élève PAR ÉLÈVE (RAPPORT.md §106). Avant, chaque ouverture de fiche lisait huit tables entières de l'établissement puis filtrait en mémoire ;
/// désormais chaque section n'interroge que les lignes de l'élève consulté, et chacune peut échouer sans entraîner les autres.
/// La consultation n'exige aucune permission particulière : tout utilisateur connecté, quel que soit son rôle, lit la fiche (décision de l'utilisateur, 2026-10-15).
/// Lecture seule : aucune méthode n'écrit.</summary>
public interface IServiceFicheEleve
{
    /// <summary>Identité à jour de l'élève (null s'il n'existe pas dans l'établissement du poste) : la fiche la relit à chaque ouverture et après chaque modification.</summary>
    Task<EleveApiDto?> ObtenirEleveAsync(Guid eleveId, CancellationToken ct);

    Task<ScolariteEleve> ObtenirScolariteAsync(Guid eleveId, CancellationToken ct);

    Task<IReadOnlyList<TuteurFiche>> ObtenirTuteursAsync(Guid eleveId, CancellationToken ct);

    /// <summary>Tuteurs de l'établissement pas encore liés à cet élève, filtrés par nom ou téléphone (30 au plus).</summary>
    Task<IReadOnlyList<TuteurLiable>> ObtenirTuteursLiablesAsync(Guid eleveId, string? terme, CancellationToken ct);

    /// <summary>Liste de contrôle : un élément par type de document de l'établissement, obligatoires en tête.</summary>
    Task<IReadOnlyList<DocumentFiche>> ObtenirDocumentsAsync(Guid eleveId, CancellationToken ct);

    /// <summary>Marque une pièce fournie (le papier a été vu, sans fichier) ou annule ce marquage (RAPPORT.md §159).</summary>
    Task DefinirPieceFournieAsync(Guid eleveId, Guid typeDocumentId, bool fournie, CancellationToken ct);

    Task<FinancesEleve> ObtenirFinancesAsync(Guid eleveId, CancellationToken ct);

    /// <summary>Périodes de notation de l'année de l'inscription la plus récente (toutes les périodes si l'élève n'a aucune inscription), par date de début.</summary>
    Task<IReadOnlyList<PeriodeFiche>> ObtenirPeriodesAsync(Guid eleveId, CancellationToken ct);

    Task<NotesEleve> ObtenirNotesAsync(Guid eleveId, Guid periodeId, CancellationToken ct);

    /// <summary>Présences de l'élève ; <paramref name="periode"/> null = toutes les dates.</summary>
    Task<PresencesEleve> ObtenirPresencesAsync(Guid eleveId, PeriodeFiche? periode, CancellationToken ct);

    Task<StatutDossier> ObtenirStatutAsync(Guid eleveId, CancellationToken ct);

    Task<SignauxEleve> ObtenirSignauxAsync(Guid eleveId, CancellationToken ct);

    Task<ResumeAvantArchivage> ObtenirResumeAvantArchivageAsync(Guid eleveId, CancellationToken ct);
}
