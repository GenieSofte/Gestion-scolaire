using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un tuteur tel que renvoyé par GET /api/tuteurs.</summary>
public sealed record TuteurApiDto(
    Guid Id, string Prenom, string Nom, string? LienParente, string TelephonePrincipal, string? TelephoneSecondaire, bool EstPayeur);

/// <summary>Corps de la requête POST /api/tuteurs.</summary>
public sealed record CreerTuteurApiRequest(
    string Prenom, string Nom, string TelephonePrincipal, string? LienParente, string? TelephoneSecondaire, bool EstPayeur);

/// <summary>Appelle les endpoints de gestion des tuteurs de l'Api GénieSchool.</summary>
public sealed class ServiceTuteurs : ServiceApiBase, ITuteurRepository
{
    /// <summary>Liste les tuteurs de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<TuteurApiDto>> ObtenirTuteursAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/tuteurs");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<TuteurApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Crée un nouveau tuteur dans l'établissement du poste courant.</summary>
    /// <param name="requete">Les données du tuteur à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du tuteur créé.</returns>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerTuteurAsync(CreerTuteurApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/tuteurs");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }
}
