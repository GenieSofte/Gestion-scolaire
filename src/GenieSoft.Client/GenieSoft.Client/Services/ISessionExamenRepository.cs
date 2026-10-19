using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction des sessions d'examens nationaux et de leurs
/// candidats, portée aujourd'hui par <see cref="ServiceSessionsExamen"/>
/// (appels HTTP réels vers api/sessions-examen). Les 4 opérations d'écriture
/// (créer une session, exporter, convoquer, enregistrer un résultat) ont été
/// ajoutées le 2026-09-21 pour brancher ExamensView (jusque-là, seule
/// Statistiques consommait ce repository, en lecture seule).</summary>
public interface ISessionExamenRepository
{
    Task<IReadOnlyList<SessionExamenApiDto>> ObtenirSessionsExamenAsync(CancellationToken ct);
    Task<IReadOnlyList<CandidatExamenApiDto>> ObtenirCandidatsAsync(Guid sessionId, CancellationToken ct);

    /// <summary>Crée une session d'examen et constitue sa liste de candidats
    /// à partir des classes choisies (tout élève actif qui y est inscrit,
    /// constitution faite côté serveur).</summary>
    Task<Guid> CreerSessionExamenAsync(CreerSessionExamenApiRequest requete, CancellationToken ct);

    /// <summary>Marque la liste des candidats comme transmise (étape 1→2 du stepper).</summary>
    Task ExporterListeCandidatsAsync(Guid sessionId, CancellationToken ct);

    /// <summary>Marque les candidats de la session comme convoqués (étape 2→3 du stepper).</summary>
    Task MarquerCandidatsConvoquesAsync(Guid sessionId, CancellationToken ct);

    /// <summary>Enregistre le résultat d'un candidat (Admis/Ajourné). La
    /// session bascule automatiquement à l'étape 4 côté serveur dès que tous
    /// ses candidats ont un résultat.</summary>
    Task EnregistrerResultatCandidatAsync(Guid sessionId, Guid candidatId, ResultatExamenApi resultat, CancellationToken ct);

    /// <summary>Annule la transmission d'une liste de candidats, la ramenant à
    /// l'étape précédente (Point 12.1 de l'audit, retour en arrière).</summary>
    Task AnnulerTransmissionAsync(Guid sessionId, CancellationToken ct);

    /// <summary>Annule la convocation des candidats, la ramenant à l'étape
    /// précédente (Point 12.1 de l'audit, retour en arrière).</summary>
    Task AnnulerConvocationAsync(Guid sessionId, CancellationToken ct);

    /// <summary>Ajoute une classe à une session déjà créée, tant qu'elle n'a
    /// pas encore été transmise (Point 12.2 de l'audit) — renvoie le nombre
    /// de candidats ajoutés.</summary>
    Task<int> AjouterClasseAsync(Guid sessionId, Guid classeId, CancellationToken ct);

    /// <summary>Détecte les élèves inscrits après coup dans une classe déjà
    /// représentée dans la session, pas encore candidats (Point 12.3 de
    /// l'audit) — toujours vide une fois la session transmise.</summary>
    Task<IReadOnlyList<NouveauCandidatDetecteApiDto>> ObtenirCandidatsDetectesAsync(Guid sessionId, CancellationToken ct);

    /// <summary>Ajoute les candidats détectés par <see cref="ObtenirCandidatsDetectesAsync"/>
    /// (Point 12.3 de l'audit) — renvoie le nombre de candidats ajoutés.</summary>
    Task<int> AjouterCandidatsDetectesAsync(Guid sessionId, CancellationToken ct);
}
