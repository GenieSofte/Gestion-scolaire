using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Une relation élève-tuteur telle que renvoyée par GET /api/eleves-tuteurs.</summary>
public sealed record EleveTuteurApiDto(Guid Id, Guid EleveId, Guid TuteurId, bool ContactUrgence, int? OrdrePriorite);

/// <summary>Corps de la requête POST /api/eleves-tuteurs.</summary>
public sealed record CreerEleveTuteurApiRequest(Guid EleveId, Guid TuteurId, bool ContactUrgence, int? OrdrePriorite);

/// <summary>Appelle les endpoints de gestion des relations élève-tuteur de l'Api GénieSchool.</summary>
public sealed class ServiceElevesTuteurs : ServiceApiBase, IEleveTuteurRepository
{
    /// <summary>Liste les relations élève-tuteur de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<EleveTuteurApiDto>> ObtenirElevesTuteursAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/eleves-tuteurs");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<EleveTuteurApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Établit une nouvelle relation entre un élève et un tuteur.</summary>
    /// <param name="requete">Les données de la relation à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de la relation créée.</returns>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerEleveTuteurAsync(CreerEleveTuteurApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/eleves-tuteurs");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }
}
