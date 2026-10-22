using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un reçu tel que renvoyé par GET /api/recus.</summary>
public sealed record RecuApiDto(
    Guid Id, string NumeroRecu, Guid EleveId, Guid? PaiementId, decimal Montant, string? Motif, DateTime DateEmission,
    Guid? EmisPar, bool Annule, string? MotifAnnulation);

/// <summary>Appelle l'endpoint de lecture des reçus de l'Api GénieSchool.</summary>
public sealed class ServiceRecus : ServiceApiBase, IRecuRepository
{
    /// <summary>Liste les reçus de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<RecuApiDto>> ObtenirRecusAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/recus");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<RecuApiDto>>(cancellationToken: ct) ?? [];
    }
}
