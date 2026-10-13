using System;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Enregistre le contact de cet appareil et lit son statut de licence en un seul
/// appel — utilisé par ConnexionViewModel pour décider si le poste doit être bloqué, ET
/// pour s'auto-enregistrer si le serveur ne le connaît pas encore (corrige C1/C2 de la
/// revue finale du 2026-10-13).</summary>
public interface IServiceLicenceAppareil
{
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    Task<StatutLicenceApiDto> EnregistrerContactEtObtenirStatutAsync(
        Guid appareilId, string nomAppareil, string typeAppareil, string? empreinteMaterielle, CancellationToken ct);
}
