using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un type de filière tel que renvoyé par GET /api/types-filieres.</summary>
public sealed record TypeFiliereApiDto(Guid Id, string Code, string Nom, bool Systeme);

/// <summary>Corps de la requête POST /api/types-filieres.</summary>
public sealed record CreerTypeFiliereApiRequest(string Code, string Nom);

/// <summary>Abstraction des opérations sur les types de filières (CET, LET, CFPT, BTS…),
/// portée aujourd'hui par <see cref="ServiceTypesFilieres"/> (appel HTTP réel).</summary>
public interface ITypeFiliereRepository
{
    Task<IReadOnlyList<TypeFiliereApiDto>> ObtenirTypesFilieresAsync(CancellationToken ct);
    Task<Guid> CreerTypeFiliereAsync(CreerTypeFiliereApiRequest requete, CancellationToken ct);
}

/// <summary>Appelle les endpoints de gestion des types de filières de l'Api GénieSchool.</summary>
public sealed class ServiceTypesFilieres : ServiceApiBase, ITypeFiliereRepository
{
    public async Task<IReadOnlyList<TypeFiliereApiDto>> ObtenirTypesFilieresAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/types-filieres");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<TypeFiliereApiDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<Guid> CreerTypeFiliereAsync(CreerTypeFiliereApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/types-filieres");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }
}
