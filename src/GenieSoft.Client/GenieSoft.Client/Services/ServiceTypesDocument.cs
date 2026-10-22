using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un type de document tel que renvoyé par GET /api/types-document.</summary>
public sealed record TypeDocumentApiDto(Guid Id, string Nom, bool Obligatoire, bool Systeme);

/// <summary>Appelle l'endpoint de lecture des types de document de l'Api GénieSchool.</summary>
public sealed class ServiceTypesDocument : ServiceApiBase, ITypeDocumentRepository
{
    /// <summary>Liste les types de document disponibles (système + propres à l'établissement du poste courant).</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<TypeDocumentApiDto>> ObtenirTypesDocumentAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/types-document");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<TypeDocumentApiDto>>(cancellationToken: ct) ?? [];
    }
}
