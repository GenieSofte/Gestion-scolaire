using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Une affectation d'enseignant telle que renvoyée par GET
/// /api/affectations-enseignants (voir GenieSoft.Domain.Entities.AffectationEnseignant).</summary>
public sealed record AffectationEnseignantApiDto(
    Guid Id, Guid EnseignantId, Guid ClasseId, Guid MatiereId, Guid AnneeScolaireId,
    decimal? Coefficient, decimal? HeuresParSemaine, bool ProfesseurPrincipal);

/// <summary>Corps de la requête POST /api/affectations-enseignants.</summary>
public sealed record CreerAffectationEnseignantApiRequest(
    Guid EnseignantId, Guid ClasseId, Guid MatiereId, Guid AnneeScolaireId,
    decimal? Coefficient, decimal? HeuresParSemaine, bool ProfesseurPrincipal);

/// <summary>Appelle les endpoints des affectations d'enseignants de l'Api GénieSchool.</summary>
public sealed class ServiceAffectationsEnseignants : ServiceApiBase, IAffectationEnseignantRepository
{
    /// <summary>Liste les affectations d'enseignants de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/affectations-enseignants");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<AffectationEnseignantApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Crée une nouvelle affectation d'enseignant (classe + matière, éventuellement professeur principal).</summary>
    /// <param name="requete">Les données de l'affectation à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'affectation créée.</returns>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/affectations-enseignants");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    /// <summary>Archive (supprime logiquement) une affectation d'enseignant.</summary>
    /// <param name="affectationEnseignantId">Identifiant de l'affectation à archiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ArchiverAffectationEnseignantAsync(Guid affectationEnseignantId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Delete, $"api/affectations-enseignants/{affectationEnseignantId}");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
