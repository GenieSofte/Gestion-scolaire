using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un appareil (poste de synchronisation hors-ligne) tel que renvoyé par GET /api/appareils.</summary>
public sealed record AppareilApiDto(Guid Id, string NomAppareil, string TypeAppareil, DateTime? DerniereSync);

/// <summary>Appelle les endpoints de lecture des appareils de l'Api GénieSoft.</summary>
public sealed class ServiceAppareils : ServiceApiBase, IAppareilRepository
{
    public async Task<IReadOnlyList<AppareilApiDto>> ObtenirAppareilsAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/appareils");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<AppareilApiDto>>(cancellationToken: ct) ?? [];
    }
}
