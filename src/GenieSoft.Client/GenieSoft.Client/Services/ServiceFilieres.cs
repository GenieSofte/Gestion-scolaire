using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Une filière d'études telle que renvoyée par GET /api/filieres.</summary>
public sealed record FiliereApiDto(Guid Id, string Nom, Guid TypeFiliereId);

/// <summary>Corps de la requête POST /api/filieres.</summary>
public sealed record CreerFiliereApiRequest(string Nom, Guid TypeFiliereId);

/// <summary>Corps de la requête PUT /api/filieres/{id}.</summary>
public sealed record ModifierFiliereApiRequest(string Nom);

/// <summary>Abstraction des opérations sur les filières d'études proposées par l'établissement,
/// portée aujourd'hui par <see cref="ServiceFilieres"/> (appel HTTP réel).</summary>
public interface IFiliereRepository
{
    Task<IReadOnlyList<FiliereApiDto>> ObtenirFilieresAsync(CancellationToken ct);
    Task<Guid> CreerFiliereAsync(CreerFiliereApiRequest requete, CancellationToken ct);
    Task ModifierFiliereAsync(Guid filiereId, ModifierFiliereApiRequest requete, CancellationToken ct);
    Task ArchiverFiliereAsync(Guid filiereId, CancellationToken ct);
}

/// <summary>Appelle les endpoints de gestion des filières d'études de l'Api GénieSchool.</summary>
public sealed class ServiceFilieres : ServiceApiBase, IFiliereRepository
{
    public async Task<IReadOnlyList<FiliereApiDto>> ObtenirFilieresAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/filieres");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<FiliereApiDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<Guid> CreerFiliereAsync(CreerFiliereApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/filieres");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    public async Task ModifierFiliereAsync(Guid filiereId, ModifierFiliereApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Put, $"api/filieres/{filiereId}");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    public async Task ArchiverFiliereAsync(Guid filiereId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Delete, $"api/filieres/{filiereId}");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
