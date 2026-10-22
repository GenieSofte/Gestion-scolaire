using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un statut d'enseignant tel que renvoyé par GET /api/statuts-enseignants.</summary>
public sealed record StatutEnseignantApiDto(Guid Id, string Code, string Libelle, bool Systeme);

/// <summary>Corps de la requête POST /api/statuts-enseignants.</summary>
public sealed record CreerStatutEnseignantApiRequest(string Code, string Libelle);

/// <summary>Appelle les endpoints de gestion des statuts d'enseignant de l'Api GénieSchool.</summary>
public sealed class ServiceStatutsEnseignants : ServiceApiBase, IStatutEnseignantRepository
{
    /// <summary>Liste les statuts d'enseignant disponibles pour l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<StatutEnseignantApiDto>> ObtenirStatutsEnseignantsAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/statuts-enseignants");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<StatutEnseignantApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Crée un nouveau statut d'enseignant dans l'établissement du poste courant.</summary>
    /// <param name="requete">Les données du statut à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du statut créé.</returns>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerStatutEnseignantAsync(CreerStatutEnseignantApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/statuts-enseignants");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }
}
