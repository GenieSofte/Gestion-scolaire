using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un mode de paiement tel que renvoyé par GET /api/modes-paiement. EstArchive (2026-10-07,
/// audit dédié à "Enregistrer un paiement") : reflète ModePaiement.EstSupprime côté Domain — un
/// mode archivé reste dans cette liste (résolution des paiements existants qui le référencent
/// encore) mais doit être exclu de tout sélecteur de création.</summary>
public sealed record ModePaiementApiDto(Guid Id, string Code, string Libelle, bool Systeme, Guid? EtablissementId, bool EstArchive = false);

/// <summary>Corps de la requête POST /api/modes-paiement.</summary>
public sealed record CreerModePaiementApiRequest(string Code, string Libelle);

/// <summary>Appelle les endpoints de gestion des modes de paiement de l'Api GénieSchool.</summary>
public sealed class ServiceModesPaiement : ServiceApiBase, IModePaiementRepository
{
    /// <summary>Liste les modes de paiement disponibles (système + propres à l'établissement du poste courant).</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<ModePaiementApiDto>> ObtenirModesPaiementAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/modes-paiement");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<ModePaiementApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Crée un nouveau mode de paiement pour l'établissement du poste courant.</summary>
    /// <param name="requete">Les données du mode de paiement à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerModePaiementAsync(CreerModePaiementApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/modes-paiement");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    /// <summary>Archive un mode de paiement personnalisé.</summary>
    /// <param name="id">Identifiant du mode de paiement à archiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête (ex. mode système).</exception>
    public async Task ArchiverModePaiementAsync(Guid id, CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Delete, $"api/modes-paiement/{id}");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
