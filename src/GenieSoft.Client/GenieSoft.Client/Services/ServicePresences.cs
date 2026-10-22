using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Statut de présence d'un élève à une date donnée. L'ordre DOIT rester
/// identique à GenieSoft.Domain.Enums.StatutPresence.</summary>
public enum StatutPresenceApi
{
    Present,
    Absent,
    Retard,
}

/// <summary>Statut de justification d'une absence/retard. L'ordre DOIT rester
/// identique à GenieSoft.Domain.Enums.StatutJustification.</summary>
public enum StatutJustificationApi
{
    EnAttente,
    Justifiee,
    NonJustifiee,
}

/// <summary>Le type d'action qui a produit une ligne d'historique. L'ordre DOIT rester
/// identique à GenieSoft.Domain.Enums.TypeActionHistoriquePresence.</summary>
public enum TypeActionHistoriquePresenceApi
{
    Creation,
    Modification,
    Justification,
}

/// <summary>Une présence telle que renvoyée par GET /api/presences (voir backend/README.md, section Présences).</summary>
public sealed record PresenceApiDto(
    Guid Id, Guid EleveId, Guid ClasseId, DateTime Date, StatutPresenceApi Statut,
    Guid? MotifAbsenceId, StatutJustificationApi? JustificationStatut, Guid? EnregistrePar, Guid? MatiereId = null);

/// <summary>Corps de la requête POST /api/presences (voir backend/README.md, section Présences).</summary>
public sealed record CreerPresenceApiRequest(Guid EleveId, Guid ClasseId, DateTime Date, StatutPresenceApi Statut, Guid? MotifAbsenceId, Guid? MatiereId = null);

/// <summary>Corps de la requête PUT /api/presences/{id}.</summary>
public sealed record ModifierPresenceApiRequest(StatutPresenceApi Statut, Guid? MotifAbsenceId);

/// <summary>Corps de la requête POST /api/presences/{id}/justifier.</summary>
public sealed record JustifierPresenceApiRequest(StatutJustificationApi NouveauStatut);

/// <summary>Une ligne d'historique telle que renvoyée par GET /api/presences/{id}/historique.</summary>
public sealed record HistoriquePresenceApiDto(
    Guid Id, Guid PresenceId, TypeActionHistoriquePresenceApi TypeAction,
    StatutPresenceApi? AncienStatut, StatutPresenceApi? NouveauStatut,
    Guid? AncienMotifAbsenceId, Guid? NouveauMotifAbsenceId,
    StatutJustificationApi? AncienneJustification, StatutJustificationApi? NouvelleJustification,
    Guid? ModifiePar, DateTime DateAction);

/// <summary>Appelle les endpoints de gestion des présences de l'Api GénieSchool.</summary>
public sealed class ServicePresences : ServiceApiBase, IPresenceRepository
{
    /// <summary>Liste les présences de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<PresenceApiDto>> ObtenirPresencesAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/presences");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<PresenceApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Enregistre une présence ou absence pour un élève dans une classe à une date donnée.</summary>
    /// <param name="requete">Les données de la présence à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de la présence créée.</returns>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerPresenceAsync(CreerPresenceApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/presences");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    /// <summary>Modifie le statut de présence (et le motif d'absence) d'une présence déjà enregistrée.</summary>
    /// <param name="id">Identifiant de la présence à modifier.</param>
    /// <param name="requete">Le nouveau statut de présence et le motif d'absence associé.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ModifierPresenceAsync(Guid id, ModifierPresenceApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Put, $"api/presences/{id}");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    /// <summary>Justifie ou modifie le statut de justification d'une absence.</summary>
    /// <param name="id">Identifiant de la présence à justifier.</param>
    /// <param name="requete">Le nouveau statut de justification.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task JustifierAsync(Guid id, JustifierPresenceApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/presences/{id}/justifier");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    /// <summary>Historique (créations/modifications/justifications) d'une présence, le plus récent d'abord.</summary>
    /// <param name="presenceId">Identifiant de la présence.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<HistoriquePresenceApiDto>> ObtenirHistoriqueAsync(Guid presenceId, CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, $"api/presences/{presenceId}/historique");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<HistoriquePresenceApiDto>>(cancellationToken: ct) ?? [];
    }
}
