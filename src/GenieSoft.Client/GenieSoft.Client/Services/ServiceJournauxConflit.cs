using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Reproduit GenieSoft.Domain.Enums.StatutConflit (même ordre : la
/// sérialisation Json par défaut de l'Api est numérique, même convention que
/// StatutBulletinApi/StatutPresenceApi).</summary>
public enum StatutConflitApi
{
    Detecte,
    EnAnalyse,
    Resolu,
    Ignore,
}

/// <summary>Un conflit de synchronisation tel que renvoyé par GET
/// /api/journaux-conflit (voir GenieSoft.Application.JournauxConflit.Queries.
/// ObtenirJournauxConflit.JournalConflitDto). DonneesConflit/AppareilSource1Id/
/// AppareilSource2Id/ResoluParId ne sont volontairement PAS repris ici : cette
/// V1 ne les affiche jamais (voir la spec) — les champs JSON en trop du corps
/// de réponse réel sont simplement ignorés par la désérialisation.</summary>
public sealed record JournalConflitApiDto(
    Guid Id, string NomTable, Guid EnregistrementId, StatutConflitApi Statut, DateTime DetecteLe, DateTime? ResoluLe);

/// <summary>Corps de la requête POST /api/journaux-conflit/{id}/changer-statut.</summary>
public sealed record ChangerStatutConflitApiRequest(StatutConflitApi NouveauStatut);

/// <summary>Appelle les endpoints de gestion des conflits de synchronisation
/// de l'Api GénieSchool. Reste HTTP pour cette V1 : JournalConflit est déjà
/// synchronisé vers la base locale (EntitesSynchronisables) mais aucun
/// LocalJournalConflitRepository n'existe encore côté Client.Data (territoire
/// de Sidikou, voir la spec).</summary>
public sealed class ServiceJournauxConflit : ServiceApiBase, IJournalConflitRepository
{
    /// <summary>Liste les conflits de l'établissement du poste courant, filtrés par statut si précisé.</summary>
    /// <param name="filtre">Statut pour filtrer les résultats (optionnel — null renvoie tous les conflits).</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<JournalConflitApiDto>> ObtenirConflitsAsync(StatutConflitApi? filtre, CancellationToken ct)
    {
        var chemin = filtre is { } statut ? $"api/journaux-conflit?statut={statut}" : "api/journaux-conflit";
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, chemin);
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<JournalConflitApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Change le statut d'un conflit de synchronisation (Résoudre/Ignorer).</summary>
    /// <param name="id">Identifiant du conflit à modifier.</param>
    /// <param name="nouveauStatut">Le nouveau statut du conflit.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ChangerStatutAsync(Guid id, StatutConflitApi nouveauStatut, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/journaux-conflit/{id}/changer-statut");
        httpRequete.Content = JsonContent.Create(new ChangerStatutConflitApiRequest(nouveauStatut));
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
