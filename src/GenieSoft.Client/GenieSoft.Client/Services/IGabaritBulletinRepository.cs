using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Domain.Bulletins;

namespace GenieSoft.Client.Services;

/// <summary>Un gabarit de bulletin tel que renvoyé par GET /api/gabarits-bulletin.</summary>
public sealed record GabaritBulletinApiDto(
    Guid Id, string Nom, string? EnteteHtml, string? PiedPageHtml, string? ConfigurationMisePage,
    bool ParDefaut, bool Systeme, Guid? EtablissementId, bool ValidationAvantPublication,
    string? Definition = null, int Version = 1, Guid? FamilleId = null, bool Archive = false)
{
    /// <summary>Identifiant commun à toutes les versions du modèle.</summary>
    public Guid Famille => FamilleId ?? Id;

    /// <summary>La définition lue, ou null si elle est absente ou illisible.</summary>
    public DefinitionModeleBulletin? DefinitionTypee => DefinitionModeleBulletin.Lire(Definition);
}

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
