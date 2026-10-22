using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Une grille tarifaire (montant par défaut pour un type de frais, une période, un
/// secteur et un type d'enseignement donnés) telle que renvoyée par GET /api/grilles-tarifaires.
/// NiveauClasseId/NiveauClasseNom (RAPPORT.md §74) : null pour une grille générique, sinon le
/// niveau auquel cette grille s'applique spécifiquement (ex. Terminale, 6ème).</summary>
public sealed record GrilleTarifaireApiDto(
    Guid Id, Guid TypeFraisId, string TypeFraisNom, Guid PeriodeFraisId, string PeriodeFraisLibelle,
    SecteurApi Secteur, TypeEnseignementApi TypeEnseignement, decimal Montant,
    Guid? NiveauClasseId = null, string? NiveauClasseNom = null);

/// <summary>Corps de la requête POST /api/grilles-tarifaires.</summary>
public sealed record CreerGrilleTarifaireApiRequest(
    Guid TypeFraisId, Guid PeriodeFraisId, SecteurApi Secteur, TypeEnseignementApi TypeEnseignement, decimal Montant,
    Guid? NiveauClasseId = null);

/// <summary>Corps de la requête PUT /api/grilles-tarifaires/{id}.</summary>
public sealed record ModifierGrilleTarifaireApiRequest(decimal Montant);

/// <summary>Abstraction des opérations sur la grille tarifaire de l'établissement,
/// portée aujourd'hui par <see cref="ServiceGrillesTarifaires"/> (appel HTTP réel).</summary>
public interface IGrilleTarifaireRepository
{
    Task<IReadOnlyList<GrilleTarifaireApiDto>> ObtenirGrillesTarifairesAsync(CancellationToken ct);
    Task<Guid> CreerGrilleTarifaireAsync(CreerGrilleTarifaireApiRequest requete, CancellationToken ct);
    Task ModifierGrilleTarifaireAsync(Guid grilleTarifaireId, ModifierGrilleTarifaireApiRequest requete, CancellationToken ct);
    Task ArchiverGrilleTarifaireAsync(Guid grilleTarifaireId, CancellationToken ct);

    /// <summary>Résout le montant suggéré pour un type de frais/une période donnés et la classe
    /// d'un élève (RAPPORT.md §74) — <see langword="null"/> si aucune grille ne s'applique,
    /// jamais une erreur : l'assignation de frais reste possible en saisie manuelle.</summary>
    Task<decimal?> ResoudreMontantSuggereAsync(Guid typeFraisId, Guid periodeFraisId, Guid classeId, CancellationToken ct);
}

/// <summary>Appelle les endpoints de gestion de la grille tarifaire de l'Api GénieSchool.</summary>
public sealed class ServiceGrillesTarifaires : ServiceApiBase, IGrilleTarifaireRepository
{
    public async Task<IReadOnlyList<GrilleTarifaireApiDto>> ObtenirGrillesTarifairesAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/grilles-tarifaires");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<GrilleTarifaireApiDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<Guid> CreerGrilleTarifaireAsync(CreerGrilleTarifaireApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/grilles-tarifaires");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    public async Task ModifierGrilleTarifaireAsync(Guid grilleTarifaireId, ModifierGrilleTarifaireApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Put, $"api/grilles-tarifaires/{grilleTarifaireId}");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    public async Task ArchiverGrilleTarifaireAsync(Guid grilleTarifaireId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Delete, $"api/grilles-tarifaires/{grilleTarifaireId}");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    public async Task<decimal?> ResoudreMontantSuggereAsync(Guid typeFraisId, Guid periodeFraisId, Guid classeId, CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(
            HttpMethod.Get, $"api/grilles-tarifaires/resoudre?typeFraisId={typeFraisId}&periodeFraisId={periodeFraisId}&classeId={classeId}");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<decimal?>(cancellationToken: ct);
    }
}
