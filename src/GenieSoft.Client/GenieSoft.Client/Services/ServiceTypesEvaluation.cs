using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.Services;

/// <summary>Un type d'évaluation tel que renvoyé par GET /api/types-evaluation.</summary>
/// <param name="Categorie">Famille du type (RAPPORT.md §114.6.2) : elle rattache ses évaluations à une composante du modèle de bulletin.</param>
public sealed record TypeEvaluationApiDto(Guid Id, string Code, string Libelle, bool Systeme, CategorieEvaluation Categorie = CategorieEvaluation.Autre);

/// <summary>Corps de la requête POST /api/types-evaluation.</summary>
public sealed record CreerTypeEvaluationApiRequest(string Code, string Libelle, CategorieEvaluation? Categorie = null);

/// <summary>Corps de la requête PUT /api/types-evaluation/{id}.</summary>
/// <param name="Categorie">Null : la catégorie ne change pas.</param>
public sealed record ModifierTypeEvaluationApiRequest(string Code, string Libelle, CategorieEvaluation? Categorie = null);

/// <summary>Appelle les endpoints de gestion des types d'évaluation de l'Api GénieSchool.</summary>
public sealed class ServiceTypesEvaluation : ServiceApiBase, ITypeEvaluationRepository
{
    /// <summary>Liste les types d'évaluation disponibles (système + propres à l'établissement du poste courant).</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<TypeEvaluationApiDto>> ObtenirTypesEvaluationAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/types-evaluation");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<TypeEvaluationApiDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<Guid> CreerTypeEvaluationAsync(CreerTypeEvaluationApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/types-evaluation");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    public async Task ModifierTypeEvaluationAsync(Guid typeEvaluationId, ModifierTypeEvaluationApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Put, $"api/types-evaluation/{typeEvaluationId}");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    public async Task ArchiverTypeEvaluationAsync(Guid typeEvaluationId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Delete, $"api/types-evaluation/{typeEvaluationId}");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
