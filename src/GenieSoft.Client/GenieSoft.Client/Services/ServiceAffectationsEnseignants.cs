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

/// <summary>Appelle les endpoints de lecture des affectations d'enseignants de l'Api GénieSoft.</summary>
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
}
