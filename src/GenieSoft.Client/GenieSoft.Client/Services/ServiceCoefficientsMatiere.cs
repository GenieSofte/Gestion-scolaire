using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un coefficient de matière tel que renvoyé par GET /api/coefficients-matiere :
/// rattache une matière à un niveau de classe et une année scolaire (le coefficient
/// des Mathématiques n'est pas le même en 6ème qu'en Terminale).</summary>
public sealed record CoefficientMatiereApiDto(Guid Id, Guid MatiereId, Guid NiveauClasseId, Guid AnneeScolaireId, decimal Coefficient);

/// <summary>Corps de la requête POST /api/coefficients-matiere.</summary>
public sealed record CreerCoefficientMatiereApiRequest(Guid MatiereId, Guid NiveauClasseId, Guid AnneeScolaireId, decimal Coefficient);

/// <summary>Appelle les endpoints de gestion des coefficients de matière de l'Api GénieSchool.</summary>
public sealed class ServiceCoefficientsMatiere : ServiceApiBase, ICoefficientMatiereRepository
{
    /// <summary>Liste les coefficients de matière de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<CoefficientMatiereApiDto>> ObtenirCoefficientsAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/coefficients-matiere");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<CoefficientMatiereApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Crée un nouveau coefficient pour une matière, un niveau de classe et une année scolaire.</summary>
    /// <param name="requete">Les données du coefficient à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du coefficient créé.</returns>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerCoefficientAsync(CreerCoefficientMatiereApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/coefficients-matiere");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }
}
