using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Statut d'un échéancier tel que le stocke le serveur. L'ordre DOIT
/// rester identique à GenieSoft.Domain.Enums.StatutEcheancier — NOTE :
/// EnRetard n'est actuellement jamais positionné par le serveur (Echeancier.
/// AppliquerPaiement/RetirerPaiement ne produisent que Actif/Solde) ; le
/// caractère "en retard" d'un échéancier est donc calculé en direct côté
/// client depuis <see cref="EcheancierApiDto.Echeance"/>, jamais lu ici (même
/// politique que le badge "Délai dépassé" de Présences).</summary>
public enum StatutEcheancierApi
{
    Actif,
    Solde,
    EnRetard,
}

/// <summary>Un échéancier tel que renvoyé par GET /api/echeanciers.</summary>
public sealed record EcheancierApiDto(
    Guid Id, Guid EleveId, Guid TypeFraisId, Guid PeriodeFraisId, decimal MontantTotal, DateTime? Echeance,
    decimal MontantPaye, decimal Solde, StatutEcheancierApi Statut,
    decimal MontantReduction = 0m, string? MotifReduction = null, Guid? AnneeScolaireId = null, decimal? NetDuCalcule = null,
    GenieSoft.Domain.Enums.EtatEcheancier Etat = GenieSoft.Domain.Enums.EtatEcheancier.Actif)
{
    /// <summary>Le dû de ce frais (Travail 4a) : 0 s'il est annulé ou exonéré. Sans valeur (réponse d'un ancien serveur), le net de la réduction.</summary>
    public decimal NetDu => NetDuCalcule ?? MontantTotal - MontantReduction;
}

/// <summary>Corps de la requête POST /api/echeanciers. MontantReduction/MotifReduction
/// (2026-10-07, audit dédié) : trace une remise (bourse, réduction familiale…) au moment
/// même où le frais est assigné, plutôt que de la confondre avec le montant brut.</summary>
public sealed record CreerEcheancierApiRequest(
    Guid EleveId, Guid TypeFraisId, Guid PeriodeFraisId, decimal MontantTotal, DateTime? Echeance,
    decimal MontantReduction = 0m, string? MotifReduction = null, Guid? AnneeScolaireId = null);

/// <summary>Corps de la requête PUT /api/echeanciers/{id}.</summary>
public sealed record ModifierEcheancierApiRequest(
    decimal MontantTotal, DateTime? Echeance, decimal MontantReduction = 0m, string? MotifReduction = null);

/// <summary>Une période sélectionnée pour l'assignation en lot (Point 13.1 de l'audit),
/// avec sa propre échéance éditable.</summary>
public sealed record PeriodeEcheanceApiRequest(Guid PeriodeFraisId, DateTime? Echeance);

/// <summary>Corps de la requête POST /api/echeanciers/lot (Point 13.1 de l'audit) —
/// assigne un même type de frais sur plusieurs périodes en une fois.</summary>
public sealed record CreerEcheanciersApiRequest(
    Guid EleveId, Guid TypeFraisId, decimal MontantTotal, IReadOnlyList<PeriodeEcheanceApiRequest> Periodes,
    decimal MontantReduction = 0m, string? MotifReduction = null, Guid? AnneeScolaireId = null);

/// <summary>Nombre d'assignations (échéanciers) d'un élève actif, tel que renvoyé par
/// GET /api/echeanciers/assignations-par-eleve (Point 13.2 de l'audit, traçabilité).</summary>
public sealed record AssignationEleveApiDto(Guid EleveId, int NombreAssignations);

/// <summary>Appelle les endpoints de gestion des échéanciers de l'Api GénieSchool.</summary>
public sealed class ServiceEcheanciers : ServiceApiBase, IEcheancierRepository
{
    /// <summary>Liste les échéanciers de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/echeanciers");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<EcheancierApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Enregistre un nouvel échéancier pour un élève.</summary>
    /// <param name="requete">Les données de l'échéancier à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerEcheancierAsync(CreerEcheancierApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/echeanciers");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    /// <summary>Modifie un échéancier existant.</summary>
    /// <param name="id">Identifiant de l'échéancier à modifier.</param>
    /// <param name="requete">Les nouvelles données de l'échéancier.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ModifierEcheancierAsync(Guid id, ModifierEcheancierApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Put, $"api/echeanciers/{id}");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    /// <summary>Assigne un même type de frais sur plusieurs périodes en une fois
    /// (Point 13.1 de l'audit).</summary>
    /// <param name="requete">Le type de frais, le montant, et les périodes sélectionnées.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<Guid>> CreerEcheanciersAsync(CreerEcheanciersApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/echeanciers/lot");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<Guid>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Nombre d'assignations de chaque élève actif de l'établissement
    /// (Point 13.2 de l'audit, traçabilité).</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<AssignationEleveApiDto>> ObtenirAssignationsParEleveAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/echeanciers/assignations-par-eleve");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<AssignationEleveApiDto>>(cancellationToken: ct) ?? [];
    }
}
