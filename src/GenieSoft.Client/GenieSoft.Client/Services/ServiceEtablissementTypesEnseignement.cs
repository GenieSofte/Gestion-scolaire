using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

public sealed record TypeEnseignementActifApiDto(Guid Id, TypeEnseignementApi TypeEnseignement, DateTime? DateActivation);

public sealed record ActiverTypeEnseignementApiRequest(TypeEnseignementApi TypeEnseignement);

/// <summary>Abstraction des opérations sur les types d'enseignement (Général/Professionnel) activés par
/// l'établissement, portée aujourd'hui par <see cref="ServiceEtablissementTypesEnseignement"/> (appel HTTP réel).</summary>
public interface IEtablissementTypeEnseignementRepository
{
    Task<IReadOnlyList<TypeEnseignementActifApiDto>> ObtenirTypesEnseignementActifsAsync(CancellationToken ct);
    Task<Guid> ActiverTypeEnseignementAsync(ActiverTypeEnseignementApiRequest requete, CancellationToken ct);

    /// <summary>Travail 8f : une école configurée avec les deux types garde <paramref name="garde"/> et retire l'autre.
    /// Rend le nombre d'activations retirées.</summary>
    // shortcut: seul le service local (SQLite, synchronisé) le fait ; l'ancien service HTTP n'est plus branché à l'écran.
    Task<int> ConserverSeulAsync(TypeEnseignementApi garde, CancellationToken ct) =>
        throw new InvalidOperationException("Cette correction se fait depuis le poste.");
}

/// <summary>Appelle les endpoints de gestion des types d'enseignement activés de l'Api GénieSchool.</summary>
public sealed class ServiceEtablissementTypesEnseignement : ServiceApiBase, IEtablissementTypeEnseignementRepository
{
    public async Task<IReadOnlyList<TypeEnseignementActifApiDto>> ObtenirTypesEnseignementActifsAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/etablissement-types-enseignement");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<TypeEnseignementActifApiDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<Guid> ActiverTypeEnseignementAsync(ActiverTypeEnseignementApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/etablissement-types-enseignement");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }
}
