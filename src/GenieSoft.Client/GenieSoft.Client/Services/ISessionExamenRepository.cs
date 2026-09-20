using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction de lecture des sessions d'examens nationaux et de
/// leurs candidats, portée aujourd'hui par <see cref="ServiceSessionsExamen"/>
/// (appels HTTP réels vers api/sessions-examen). Volontairement minimal
/// (lecture seule) : introduit pour alimenter Statistiques (taux de
/// réussite réel par type d'examen) ; les opérations d'écriture (créer une
/// session, exporter, convoquer, enregistrer un résultat) restent à ajouter
/// quand l'écran Examens lui-même sera branché.</summary>
public interface ISessionExamenRepository
{
    Task<IReadOnlyList<SessionExamenApiDto>> ObtenirSessionsExamenAsync(CancellationToken ct);
    Task<IReadOnlyList<CandidatExamenApiDto>> ObtenirCandidatsAsync(Guid sessionId, CancellationToken ct);
}
