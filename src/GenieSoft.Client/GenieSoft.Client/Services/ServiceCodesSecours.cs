using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Réponse de GET /api/utilisateurs/moi/codes-secours.</summary>
public sealed record EtatCodesSecoursApiDto(int Restants, DateTime? GenereLe);

/// <summary>Réponse de POST /api/utilisateurs/moi/codes-secours : les codes en clair, rendus une seule fois.</summary>
public sealed record CodesSecoursGeneresApiDto(IReadOnlyList<string> Codes, DateTime GenereLe);

internal sealed record GenererCodesSecoursApiRequest(string MotDePasseActuel);

/// <summary>Codes de secours du compte connecté (mot de passe oublié, lot 2). En ligne seulement : le serveur seul les connaît.</summary>
public interface IServiceCodesSecours
{
    Task<EtatCodesSecoursApiDto> ObtenirEtatAsync(CancellationToken ct);

    /// <exception cref="AppelApiEchoueException">Mot de passe refusé (code 400) ou autre échec, avec un message lisible.</exception>
    Task<CodesSecoursGeneresApiDto> GenererAsync(string motDePasseActuel, CancellationToken ct);
}

public sealed class ServiceCodesSecours : ServiceApiBase, IServiceCodesSecours
{
    public async Task<EtatCodesSecoursApiDto> ObtenirEtatAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/utilisateurs/moi/codes-secours");
        using var reponse = await Http.SendAsync(requete, ct);
        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct), (int)reponse.StatusCode);

        return await reponse.Content.ReadFromJsonAsync<EtatCodesSecoursApiDto>(cancellationToken: ct)
            ?? throw new AppelApiEchoueException("Réponse du serveur invalide.");
    }

    public async Task<CodesSecoursGeneresApiDto> GenererAsync(string motDePasseActuel, CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/utilisateurs/moi/codes-secours");
        requete.Content = JsonContent.Create(new GenererCodesSecoursApiRequest(motDePasseActuel));
        using var reponse = await Http.SendAsync(requete, ct);
        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct), (int)reponse.StatusCode);

        return await reponse.Content.ReadFromJsonAsync<CodesSecoursGeneresApiDto>(cancellationToken: ct)
            ?? throw new AppelApiEchoueException("Réponse du serveur invalide.");
    }
}
