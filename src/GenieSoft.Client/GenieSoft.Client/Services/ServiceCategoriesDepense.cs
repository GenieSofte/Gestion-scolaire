using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Une catégorie de dépense telle que renvoyée par GET /api/categories-depense.</summary>
public sealed record CategorieDepenseApiDto(Guid Id, string Nom, bool Systeme, Guid? EtablissementId, bool EstArchive = false);

/// <summary>Corps de la requête POST /api/categories-depense.</summary>
public sealed record CreerCategorieDepenseApiRequest(string Nom);

/// <summary>Appelle les endpoints de gestion des catégories de dépense de l'Api GénieSchool.</summary>
public sealed class ServiceCategoriesDepense : ServiceApiBase, ICategorieDepenseRepository
{
    public async Task<IReadOnlyList<CategorieDepenseApiDto>> ObtenirCategoriesDepenseAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/categories-depense");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<CategorieDepenseApiDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<Guid> CreerCategorieDepenseAsync(CreerCategorieDepenseApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/categories-depense");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    public async Task ArchiverCategorieDepenseAsync(Guid id, CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Delete, $"api/categories-depense/{id}");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
