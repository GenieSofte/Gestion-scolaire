using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.Services;

/// <summary>Une matière telle que renvoyée par GET /api/matieres (voir backend/README.md, section Matières).</summary>
/// <param name="OrdreBulletin">Place de la matière sur le bulletin (croissante).</param>
/// <param name="GroupeBulletin">Groupe facultatif, pour des sous-totaux.</param>
/// <param name="Nature">Rôle dans le calcul : normale, conduite, EPS ou facultative.</param>
public sealed record MatiereApiDto(
    Guid Id, string Nom, string? Code, bool EstSupprime = false, int OrdreBulletin = 0, string? GroupeBulletin = null,
    NatureMatiere Nature = NatureMatiere.Normale);

/// <summary>Corps de la requête POST /api/matieres (voir backend/README.md, section Matières).</summary>
public sealed record CreerMatiereApiRequest(string Nom, string? Code);

/// <summary>Corps de la requête PUT /api/matieres/{id}.</summary>
/// <param name="Presentation">Null : la place, le groupe et la nature de la matière sur le bulletin ne changent pas.</param>
public sealed record ModifierMatiereApiRequest(string Nom, string? Code, PresentationMatiereApi? Presentation = null);

/// <summary>Place, groupe et nature d'une matière sur le bulletin.</summary>
public sealed record PresentationMatiereApi(int Ordre, string? Groupe, NatureMatiere Nature);

/// <summary>Appelle les endpoints de gestion des matières de l'Api GénieSchool.</summary>
public sealed class ServiceMatieres : ServiceApiBase, IMatiereRepository
{
    /// <summary>Liste les matières de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/matieres");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<MatiereApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Crée une nouvelle matière dans l'établissement du poste courant.</summary>
    /// <param name="requete">Les données de la matière à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de la matière créée.</returns>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/matieres");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    /// <summary>Modifie l'identité (nom, code) d'une matière existante.</summary>
    /// <param name="matiereId">Identifiant de la matière à modifier.</param>
    /// <param name="requete">Les nouvelles données de la matière.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Put, $"api/matieres/{matiereId}");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    /// <summary>Archive (supprime logiquement) une matière.</summary>
    /// <param name="matiereId">Identifiant de la matière à archiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Delete, $"api/matieres/{matiereId}");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    /// <summary>Annule l'archivage d'une matière.</summary>
    /// <param name="matiereId">Identifiant de la matière à réactiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/matieres/{matiereId}/reactiver");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
