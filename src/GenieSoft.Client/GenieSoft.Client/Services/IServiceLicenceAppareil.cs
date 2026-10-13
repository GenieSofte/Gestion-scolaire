using System;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Lit le statut de licence d'un appareil auprès de l'Api — utilisé par
/// ConnexionViewModel pour décider si le poste doit être bloqué.</summary>
public interface IServiceLicenceAppareil
{
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    Task<StatutLicenceApiDto> ObtenirStatutAsync(Guid appareilId, CancellationToken ct);
}
