using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.Services;

/// <summary>Statut de licence d'un appareil, tel que renvoyé par
/// POST /api/appareils/licence.</summary>
public sealed record StatutLicenceApiDto(StatutLicenceAppareil Statut, bool EstBloque);

/// <summary>Corps de la requête envoyée à POST /api/appareils/licence.</summary>
public sealed record EnregistrerContactLicenceRequeteApiDto(Guid AppareilId, string NomAppareil, string TypeAppareil, string? EmpreinteMaterielle);

/// <summary>Appelle l'endpoint d'enregistrement-et-statut de licence — utilisé exclusivement
/// par ConnexionViewModel pour décider si le poste doit être bloqué.</summary>
public sealed class ServiceLicenceAppareil : ServiceApiBase, IServiceLicenceAppareil
{
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<StatutLicenceApiDto> EnregistrerContactEtObtenirStatutAsync(
        Guid appareilId, string nomAppareil, string typeAppareil, string? empreinteMaterielle, CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/appareils/licence");
        requete.Content = JsonContent.Create(new EnregistrerContactLicenceRequeteApiDto(appareilId, nomAppareil, typeAppareil, empreinteMaterielle));
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct), (int)reponse.StatusCode);

        return await reponse.Content.ReadFromJsonAsync<StatutLicenceApiDto>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Réponse vide de l'Api de statut de licence.");
    }
}
