using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un motif d'absence tel que renvoyé par GET /api/motifs-absence.</summary>
public sealed record MotifAbsenceApiDto(Guid Id, string Code, string Libelle, bool Systeme, Guid? EtablissementId);

/// <summary>Appelle les endpoints de lecture des motifs d'absence de l'Api GénieSchool.</summary>
public sealed class ServiceMotifsAbsence : ServiceApiBase, IMotifAbsenceRepository
{
    /// <summary>Liste les motifs d'absence disponibles (système + propres à l'établissement du poste courant).</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<MotifAbsenceApiDto>> ObtenirMotifsAbsenceAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/motifs-absence");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<MotifAbsenceApiDto>>(cancellationToken: ct) ?? [];
    }
}
