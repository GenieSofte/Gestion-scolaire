using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un rôle tel que renvoyé par GET /api/roles.</summary>
public sealed record RoleApiDto(Guid Id, string Code, string Nom, string? Description, bool Systeme);

/// <summary>Appelle l'endpoint de lecture des rôles de l'Api GénieSchool.</summary>
public sealed class ServiceRoles : ServiceApiBase, IRoleRepository
{
    /// <summary>Liste les rôles attribuables dans l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<RoleApiDto>> ObtenirRolesAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/roles");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<RoleApiDto>>(cancellationToken: ct) ?? [];
    }
}
