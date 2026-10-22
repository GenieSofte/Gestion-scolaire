using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Appelle les endpoints de lecture des gabarits de bulletin de l'Api GénieSchool.</summary>
public sealed class ServiceGabaritsBulletin : ServiceApiBase, IGabaritBulletinRepository
{
    /// <summary>Liste les gabarits de bulletin visibles par l'établissement du poste courant
    /// (système + ceux de l'établissement — voir GabaritsBulletinController).</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<GabaritBulletinApiDto>> ObtenirGabaritsBulletinAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/gabarits-bulletin");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<GabaritBulletinApiDto>>(cancellationToken: ct) ?? [];
    }
}
