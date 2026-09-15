using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un enseignant tel que renvoyé par GET /api/enseignants (voir backend/README.md, section Enseignants).</summary>
public sealed record EnseignantApiDto(Guid Id, string Prenom, string Nom, Guid StatutEnseignantId, bool Actif);

/// <summary>Corps de la requête POST /api/enseignants (voir backend/README.md, section Enseignants).</summary>
public sealed record CreerEnseignantApiRequest(
    string Prenom, string Nom, Guid StatutEnseignantId,
    string? CodeEnseignant, string? Sexe, string? Telephone, string? Qualification, string? Specialite);

/// <summary>Appelle les endpoints de gestion des enseignants de l'Api GénieSoft.</summary>
public sealed class ServiceEnseignants : ServiceApiBase, IEnseignantRepository
{
    /// <summary>Liste les enseignants de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/enseignants");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<EnseignantApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Enregistre un nouvel enseignant dans l'établissement du poste courant.</summary>
    /// <param name="requete">Les données de l'enseignant à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'enseignant créé.</returns>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/enseignants");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }
}
