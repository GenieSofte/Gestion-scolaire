using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Secteur d'un établissement. L'ordre DOIT rester identique à
/// GenieSoft.Domain.Enums.Secteur (sérialisation Json numérique).</summary>
public enum SecteurApi
{
    Public,
    Prive,
}

/// <summary>L'identité de l'établissement telle que renvoyée par GET /api/etablissement.
/// <see cref="Secteur"/> n'est jamais modifiable après la création de l'établissement.</summary>
public sealed record EtablissementApiDto(
    Guid Id, string Nom, SecteurApi Secteur, string? Ville, string? Region, string? Telephone, string? Email,
    string? LogoUrl, string? NomSignataire, string? FonctionSignataire, string? NumeroAgrement);

/// <summary>Corps de la requête PUT /api/etablissement/identite.</summary>
public sealed record ModifierIdentiteEtablissementApiRequest(
    string Nom, string? Ville, string? Region, string? Telephone, string? Email,
    string? LogoUrl, string? NomSignataire, string? FonctionSignataire, string? NumeroAgrement);

/// <summary>Abstraction des opérations sur l'identité de l'établissement, portée aujourd'hui par
/// <see cref="ServiceEtablissement"/> (appel HTTP réel).</summary>
public interface IEtablissementRepository
{
    Task<EtablissementApiDto> ObtenirEtablissementAsync(CancellationToken ct);
    Task ModifierIdentiteAsync(ModifierIdentiteEtablissementApiRequest requete, CancellationToken ct);
}

/// <summary>Appelle les endpoints de gestion de l'identité de l'établissement de l'Api GénieSoft.</summary>
public sealed class ServiceEtablissement : ServiceApiBase, IEtablissementRepository
{
    /// <summary>Récupère l'identité de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<EtablissementApiDto> ObtenirEtablissementAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/etablissement");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return (await reponse.Content.ReadFromJsonAsync<EtablissementApiDto>(cancellationToken: ct))!;
    }

    /// <summary>Modifie l'identité de l'établissement du poste courant (le secteur n'est jamais modifié).</summary>
    /// <param name="requete">Les nouvelles données d'identité.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ModifierIdentiteAsync(ModifierIdentiteEtablissementApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Put, "api/etablissement/identite");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
