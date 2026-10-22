using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>
/// Statut de paiement d'un élève, tel que calculé par
/// SyntheseFinanciereCalculateur (backend) : "AJour" est le statut par
/// défaut tant qu'aucune échéance n'a été facturée ou payée, "Partiel" et
/// "Solde" décrivent un paiement en cours/terminé — "EnRetard" existe dans
/// l'énumération mais n'est actuellement JAMAIS produit par le calcul
/// (aucune comparaison à une date d'échéance n'est faite), il apparaîtra
/// donc toujours à 0 ici tant que ce calcul ne change pas côté backend.
/// L'ordre DOIT rester identique à GenieSoft.Domain.Enums.StatutPaiementEleve
/// (System.Text.Json sérialise les enums comme des entiers par défaut).
/// </summary>
public enum StatutPaiementEleveApi
{
    AJour,
    Partiel,
    EnRetard,
    Solde,
}

/// <summary>Une synthèse financière d'élève telle que renvoyée par GET /api/syntheses-financieres.</summary>
public sealed record SyntheseFinanciereApiDto(Guid Id, Guid EleveId, decimal TotalDu, decimal TotalPaye, decimal SoldeRestant, StatutPaiementEleveApi StatutPaiement);

/// <summary>Appelle l'endpoint de synthèse financière de l'Api GénieSchool.</summary>
public sealed class ServiceSynthesesFinancieres : ServiceApiBase, ISyntheseFinanciereRepository
{
    /// <summary>Obtient la synthèse financière de tous les élèves de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<SyntheseFinanciereApiDto>> ObtenirSynthesesFinancieresAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/syntheses-financieres");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<SyntheseFinanciereApiDto>>(cancellationToken: ct) ?? [];
    }
}
