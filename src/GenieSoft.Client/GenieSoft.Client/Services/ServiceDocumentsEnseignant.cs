using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un document d'enseignant tel que renvoyé par
/// GET /api/enseignants/{id}/documents (métadonnées seulement, sans le contenu binaire).</summary>
public sealed record DocumentEnseignantApiDto(Guid Id, string Type, string NomFichier, string TypeContenu, int TailleOctets, DateTime DateCreation);

/// <summary>Appelle les endpoints de gestion des documents d'enseignant de l'Api GénieSchool.</summary>
public sealed class ServiceDocumentsEnseignant : ServiceApiBase, IDocumentEnseignantRepository
{
    private sealed record EspaceStockageApiDto(long Utilise, long Quota);

    /// <summary>Travail 13c : GET api/etablissement/stockage ; null si le serveur ne répond pas.</summary>
    public async Task<(long Utilise, long Quota)?> ObtenirEspaceAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/etablissement/stockage");
        using var reponse = await Http.SendAsync(requete, ct);
        if (!reponse.IsSuccessStatusCode) return null;
        return await reponse.Content.ReadFromJsonAsync<EspaceStockageApiDto>(cancellationToken: ct) is { } e ? (e.Utilise, e.Quota) : null;
    }

    /// <summary>Liste les documents déposés pour un enseignant.</summary>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<DocumentEnseignantApiDto>> ObtenirDocumentsAsync(Guid enseignantId, CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, $"api/enseignants/{enseignantId}/documents");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct), (int)reponse.StatusCode);

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<DocumentEnseignantApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Dépose un document pour un enseignant (multipart/form-data). Un document déjà
    /// présent pour ce type est remplacé côté Api.</summary>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> DeposerDocumentAsync(Guid enseignantId, string type, string nomFichier, string typeContenu, byte[] contenu, CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/enseignants/{enseignantId}/documents");

        using var contenuMultipart = new MultipartFormDataContent();
        contenuMultipart.Add(new StringContent(type), "type");
        var contenuFichier = new ByteArrayContent(contenu);
        contenuFichier.Headers.ContentType = new MediaTypeHeaderValue(typeContenu);
        contenuMultipart.Add(contenuFichier, "fichier", nomFichier);
        requete.Content = contenuMultipart;

        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct), (int)reponse.StatusCode);

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    /// <summary>Télécharge le contenu binaire d'un document.</summary>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<(string NomFichier, string TypeContenu, byte[] Contenu)> TelechargerDocumentAsync(Guid enseignantId, Guid documentId, CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, $"api/enseignants/{enseignantId}/documents/{documentId}/contenu");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct), (int)reponse.StatusCode);

        var contenu = await reponse.Content.ReadAsByteArrayAsync(ct);
        var nomFichier = reponse.Content.Headers.ContentDisposition?.FileNameStar
            ?? reponse.Content.Headers.ContentDisposition?.FileName
            ?? "document";
        var typeContenu = reponse.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
        return (nomFichier.Trim('"'), typeContenu, contenu);
    }
}
