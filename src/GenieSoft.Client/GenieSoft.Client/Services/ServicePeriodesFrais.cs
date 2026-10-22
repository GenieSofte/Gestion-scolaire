using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Une période de frais telle que renvoyée par GET /api/periodes-frais. EstArchive
/// (2026-10-06, audit dédié) : même raisonnement que TypeFraisApiDto.EstArchive.</summary>
public sealed record PeriodeFraisApiDto(Guid Id, string Code, string Libelle, bool Systeme, Guid? EtablissementId, bool EstArchive = false);

/// <summary>Corps de la requête POST /api/periodes-frais.</summary>
public sealed record CreerPeriodeFraisApiRequest(string Code, string Libelle);

/// <summary>Appelle les endpoints de gestion des périodes de frais de l'Api GénieSchool.</summary>
public sealed class ServicePeriodesFrais : ServiceApiBase, IPeriodeFraisRepository
{
    /// <summary>Liste les périodes de frais disponibles (système + propres à l'établissement du poste courant).</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<PeriodeFraisApiDto>> ObtenirPeriodesFraisAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/periodes-frais");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<PeriodeFraisApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Crée une nouvelle période de frais pour l'établissement du poste courant.</summary>
    /// <param name="requete">Les données de la période de frais à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerPeriodeFraisAsync(CreerPeriodeFraisApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/periodes-frais");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    /// <summary>Archive une période de frais personnalisée.</summary>
    /// <param name="id">Identifiant de la période de frais à archiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête (ex. période système).</exception>
    public async Task ArchiverPeriodeFraisAsync(Guid id, CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Delete, $"api/periodes-frais/{id}");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    // Renommer et restaurer n'ont pas encore de point d'accès REST (RAPPORT.md §100, Phase 2) : ils ne s'exécutent que sur le poste, via
    // ServicePeriodesFraisLocal — le seul enregistré au conteneur. Ce service HTTP ne l'est plus et ne reste là que pour le contrat.
    public Task RenommerPeriodeFraisAsync(Guid id, string libelle, CancellationToken ct) =>
        throw new AppelApiEchoueException("Cette opération n'est disponible que sur le poste.");

    public Task RestaurerPeriodeFraisAsync(Guid id, CancellationToken ct) =>
        throw new AppelApiEchoueException("Cette opération n'est disponible que sur le poste.");
}
