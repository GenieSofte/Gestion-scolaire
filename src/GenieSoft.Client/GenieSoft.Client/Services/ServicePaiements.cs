using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un paiement tel que renvoyé par GET /api/paiements.</summary>
public sealed record PaiementApiDto(
    Guid Id, Guid EleveId, Guid EcheancierId, decimal Montant, DateTime DatePaiement, Guid ModePaiementId,
    string? ReferenceTransaction, Guid? RecuId, Guid? EnregistrePar);

/// <summary>Corps de la requête POST /api/paiements.</summary>
public sealed record CreerPaiementApiRequest(
    Guid EleveId, Guid EcheancierId, decimal Montant, DateTime DatePaiement, Guid ModePaiementId,
    string? ReferenceTransaction, string NumeroRecu, string? MotifRecu);

/// <summary>Appelle les endpoints de gestion des paiements de l'Api GénieSoft.</summary>
public sealed class ServicePaiements : ServiceApiBase, IPaiementRepository
{
    /// <summary>Liste les paiements de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<PaiementApiDto>> ObtenirPaiementsAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/paiements");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<PaiementApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Enregistre un nouveau paiement pour un élève.</summary>
    /// <param name="requete">Les données du paiement à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerPaiementAsync(CreerPaiementApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/paiements");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }
}
