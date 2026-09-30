using System;

namespace GenieSoft.Client.Services;

/// <summary>Projection d'un <c>ChangementSortant</c> (Client.Data) en
/// quarantaine, pour l'écran Anomalies de synchronisation — pas un DTO API :
/// cette donnée ne quitte jamais ce poste, d'où l'absence du suffixe
/// « ApiDto » utilisé partout ailleurs dans ce projet pour les DTO qui, eux,
/// transitent par HTTP.</summary>
public sealed record ElementQuarantaineDto(
    Guid Id,
    string NomTable,
    Guid EnregistrementId,
    string TypeOperation,
    DateTime DateEnregistrement,
    int NbTentatives,
    string? DerniereErreur,
    DateTime? DateQuarantaine);
