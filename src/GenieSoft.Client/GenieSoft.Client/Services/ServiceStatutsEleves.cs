using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un statut d'élève tel que renvoyé par GET /api/statuts-eleves.</summary>
public sealed record StatutEleveApiDto(Guid Id, string Code, string Libelle, bool Systeme);

/// <summary>Appelle les endpoints de gestion des statuts d'élève de l'Api GénieSoft.</summary>
public sealed class ServiceStatutsEleves : ServiceApiBase, IStatutEleveRepository
{
    /// <summary>Liste les statuts d'élève disponibles pour l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/statuts-eleves");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<StatutEleveApiDto>>(cancellationToken: ct) ?? [];
    }
}
