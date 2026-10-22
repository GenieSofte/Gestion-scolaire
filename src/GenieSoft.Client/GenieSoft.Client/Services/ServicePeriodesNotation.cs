using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Une période de notation telle que renvoyée par GET /api/periodes-notation.</summary>
public sealed record PeriodeNotationApiDto(Guid Id, Guid AnneeScolaireId, string Nom, DateTime DateDebut, DateTime DateFin, bool Cloturee, bool EnCours);

/// <summary>Corps de la requête POST /api/periodes-notation.</summary>
public sealed record CreerPeriodeNotationApiRequest(Guid AnneeScolaireId, string Nom, DateTime DateDebut, DateTime DateFin);

/// <summary>Corps de la requête PUT /api/periodes-notation/{id}.</summary>
public sealed record ModifierPeriodeNotationApiRequest(string Nom, DateTime DateDebut, DateTime DateFin);

/// <summary>Appelle les endpoints de gestion des périodes de notation de l'Api GénieSchool.</summary>
public sealed class ServicePeriodesNotation : ServiceApiBase, IPeriodeNotationRepository
{
    /// <summary>Liste les périodes de notation de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/periodes-notation");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<PeriodeNotationApiDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<Guid> CreerPeriodeNotationAsync(CreerPeriodeNotationApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/periodes-notation");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    public async Task ModifierPeriodeNotationAsync(Guid periodeNotationId, ModifierPeriodeNotationApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Put, $"api/periodes-notation/{periodeNotationId}");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    public async Task ArchiverPeriodeNotationAsync(Guid periodeNotationId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Delete, $"api/periodes-notation/{periodeNotationId}");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
