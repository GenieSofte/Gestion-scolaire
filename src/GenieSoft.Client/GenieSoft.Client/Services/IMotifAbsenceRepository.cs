using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Abstraction de lecture des motifs d'absence (Maladie, non
/// justifié…), portée aujourd'hui par <see cref="ServiceMotifsAbsence"/>
/// (appel HTTP réel). Lecture seule ici : leur gestion (créer) relève des
/// Paramètres académiques, hors périmètre de l'écran Présences.</summary>
public interface IMotifAbsenceRepository
{
    Task<IReadOnlyList<MotifAbsenceApiDto>> ObtenirMotifsAbsenceAsync(CancellationToken ct);
}
