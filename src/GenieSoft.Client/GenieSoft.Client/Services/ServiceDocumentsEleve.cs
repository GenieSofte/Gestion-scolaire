using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un document élève tel que renvoyé par GET /api/documents-eleve — métadonnées seulement (pas de contenu binaire, voir DocumentsEleveController).</summary>
public sealed record DocumentEleveApiDto(Guid Id, Guid EleveId, Guid TypeDocumentId, bool Fourni, string? CheminFichier);

/// <summary>Appelle l'endpoint de lecture des documents élève de l'Api GénieSchool.</summary>
public sealed class ServiceDocumentsEleve : ServiceApiBase, IDocumentEleveRepository
{
    /// <summary>Liste les documents élève de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<DocumentEleveApiDto>> ObtenirDocumentsEleveAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/documents-eleve");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<DocumentEleveApiDto>>(cancellationToken: ct) ?? [];
    }
}
