using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un gabarit de bulletin tel que renvoyé par GET /api/gabarits-bulletin.</summary>
public sealed record GabaritBulletinApiDto(
    Guid Id, string Nom, string? EnteteHtml, string? PiedPageHtml, string? ConfigurationMisePage,
    bool ParDefaut, bool Systeme, Guid? EtablissementId, bool ValidationAvantPublication);

/// <summary>Abstraction des opérations de lecture sur les gabarits de bulletin (Point 2 de
/// l'audit, rendu piloté par gabarit) — portée soit par <see cref="ServiceGabaritsBulletin"/>
/// (appel HTTP réel) soit par <see cref="ServiceGabaritsBulletinLocal"/> (SQLite local, source
/// de vérité hors-ligne). Lecture seule côté Client : la création d'un gabarit personnalisé
/// reste un écran de paramétrage hors périmètre de ce lot (seuls les gabarits système, seedés,
/// sont consommés aujourd'hui par le rendu du bulletin).</summary>
public interface IGabaritBulletinRepository
{
    Task<IReadOnlyList<GabaritBulletinApiDto>> ObtenirGabaritsBulletinAsync(CancellationToken ct);
}
