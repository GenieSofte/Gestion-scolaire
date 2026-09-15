using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Une année scolaire telle que renvoyée par GET /api/annees-scolaires.</summary>
public sealed record AnneeScolaireApiDto(Guid Id, string Libelle, DateTime DateDebut, DateTime DateFin);

/// <summary>Appelle les endpoints de gestion des années scolaires de l'Api GénieSoft.</summary>
public sealed class ServiceAnneesScolaires : ServiceApiBase, IAnneeScolaireRepository
{
    /// <summary>Liste les années scolaires de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/annees-scolaires");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<AnneeScolaireApiDto>>(cancellationToken: ct) ?? [];
    }
}
