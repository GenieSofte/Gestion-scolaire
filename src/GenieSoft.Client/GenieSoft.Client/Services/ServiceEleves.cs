using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>DateNaissance/Sexe : ajoutés au lot 3e (Statistiques) pour les
/// calculs de tranches d'âge et de répartition par sexe. Le serveur
/// (GET /api/eleves) ne renvoie pas encore ces deux champs — sans
/// conséquence, ServiceEleves (HTTP) n'est appelé par aucun écran câblé
/// depuis la fin du lot 3b (voir le plan du lot 3e, Task 1).</summary>
public sealed record EleveApiDto(
    Guid Id, string NumeroMatricule, string Prenom, string Nom, Guid StatutEleveId, bool Actif,
    DateTime DateNaissance, string? Sexe);

/// <summary>Corps de la requête POST /api/eleves (voir backend/README.md, section Élèves).</summary>
public sealed record CreerEleveApiRequest(string NumeroMatricule, string Prenom, string Nom, DateTime DateNaissance, Guid StatutEleveId, string? Sexe);

/// <summary>Corps de la requête POST /api/eleves/{id}/changer-statut.</summary>
public sealed record ChangerStatutEleveApiRequest(Guid NouveauStatutId);

/// <summary>Appelle les endpoints de gestion des élèves de l'Api GénieSoft.</summary>
public sealed class ServiceEleves : ServiceApiBase, IEleveRepository
{
    /// <summary>Liste les élèves de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête (ex. session expirée).</exception>
    public async Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/eleves");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<EleveApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Enregistre un nouvel élève dans l'établissement du poste courant.</summary>
    /// <param name="requete">Les données de l'élève à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'élève créé.</returns>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/eleves");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    /// <summary>Change le statut d'un élève de l'établissement du poste courant.</summary>
    /// <param name="eleveId">Identifiant de l'élève.</param>
    /// <param name="nouveauStatutId">Identifiant du nouveau statut.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/eleves/{eleveId}/changer-statut");
        httpRequete.Content = JsonContent.Create(new ChangerStatutEleveApiRequest(nouveauStatutId));
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
