using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un document généré tel que renvoyé par GET /api/documents-generes.
/// <see cref="CheminFichier"/> n'est jamais renseigné côté serveur — aucun
/// endpoint de téléchargement de fichier binaire n'existe ; le contenu
/// téléchargeable est reconstruit côté client (voir DocumentsViewModel).</summary>
public sealed record DocumentGenereApiDto(Guid Id, Guid EleveId, string TypeDocument, string? CheminFichier, DateTime GenereLe, Guid? GenerePar);

public sealed record CreerDocumentGenereApiRequest(Guid EleveId, string TypeDocument);

/// <summary>Appelle les endpoints de lecture/écriture des documents générés
/// de l'Api GénieSchool.</summary>
public sealed class ServiceDocumentsGeneres : ServiceApiBase, IDocumentGenereRepository
{
    /// <summary>Liste les documents générés de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<DocumentGenereApiDto>> ObtenirDocumentsGeneresAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/documents-generes");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<DocumentGenereApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Enregistre la génération d'un nouveau document pour un élève.</summary>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerDocumentGenereAsync(CreerDocumentGenereApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/documents-generes");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    /// <summary>Supprime définitivement un document généré.</summary>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task SupprimerDocumentGenereAsync(Guid id, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Delete, $"api/documents-generes/{id}");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
