using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.Services;

/// <summary>Statut de licence d'un appareil, tel que renvoyé par
/// GET /api/appareils/{id}/statut-licence.</summary>
public sealed record StatutLicenceApiDto(StatutLicenceAppareil Statut, bool EstBloque);

/// <summary>Appelle l'endpoint de lecture du statut de licence — utilisé exclusivement
/// par ConnexionViewModel pour décider si le poste doit être bloqué.</summary>
public sealed class ServiceLicenceAppareil : ServiceApiBase, IServiceLicenceAppareil
{
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<StatutLicenceApiDto> ObtenirStatutAsync(Guid appareilId, CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, $"api/appareils/{appareilId}/statut-licence");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<StatutLicenceApiDto>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Réponse vide de l'Api de statut de licence.");
    }
}
