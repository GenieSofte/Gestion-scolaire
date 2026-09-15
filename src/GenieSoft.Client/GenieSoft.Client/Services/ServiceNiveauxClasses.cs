using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un niveau de classe tel que renvoyé par GET /api/niveaux-classes.</summary>
public sealed record NiveauClasseApiDto(Guid Id, string Nom, CycleApi Cycle);

/// <summary>Appelle les endpoints de gestion des niveaux de classe de l'Api GénieSoft.</summary>
public sealed class ServiceNiveauxClasses : ServiceApiBase, INiveauClasseRepository
{
    /// <summary>Liste les niveaux de classe disponibles pour l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<NiveauClasseApiDto>> ObtenirNiveauxClassesAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/niveaux-classes");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<NiveauClasseApiDto>>(cancellationToken: ct) ?? [];
    }
}
