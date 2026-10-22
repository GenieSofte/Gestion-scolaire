using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un statut d'élève tel que renvoyé par GET /api/statuts-eleves.
/// CompteCommeActif ajouté le 2026-10-02 (correction d'un bug réel : voir
/// Eleve/ElevesListeViewModel.ArchiverAsync/ReactiverAsync) — absent jusqu'ici
/// du DTO client alors que l'Api l'expose déjà (StatutEleveDto), silencieusement
/// perdu à la désérialisation JSON.</summary>
public sealed record StatutEleveApiDto(Guid Id, string Code, string Libelle, bool Systeme, bool CompteCommeActif = true);

/// <summary>Corps de la requête POST /api/statuts-eleves (2026-10-02,
/// RAPPORT.md §39.19).</summary>
public sealed record CreerStatutEleveApiRequest(string Code, string Libelle, bool CompteCommeActif = true);

/// <summary>Appelle les endpoints de gestion des statuts d'élève de l'Api GénieSchool.</summary>
public sealed class ServiceStatutsEleves : ServiceApiBase, IStatutEleveRepository
{
    /// <summary>Liste les statuts d'élève disponibles pour l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/statuts-eleves");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<StatutEleveApiDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/statuts-eleves");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }
}
