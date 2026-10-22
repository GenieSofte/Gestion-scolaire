using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Appelle l'endpoint de génération des synthèses de période de l'Api GénieSchool.</summary>
public sealed class ServiceSynthesesPeriode : ServiceApiBase, ISynthesePeriodeRepository
{
    /// <summary>Régénère les synthèses de période (moyennes, rangs) de tous les élèves
    /// d'une classe pour une période — idempotent, remplace les synthèses existantes.</summary>
    /// <param name="classeId">Identifiant de la classe.</param>
    /// <param name="periodeId">Identifiant de la période de notation.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task GenererSynthesesAsync(Guid classeId, Guid periodeId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/syntheses-periode/generer");
        httpRequete.Content = JsonContent.Create(new { ClasseId = classeId, PeriodeId = periodeId });
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
