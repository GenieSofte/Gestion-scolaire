using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Une entrée du journal d'audit telle que renvoyée par GET /api/journal-audit. Les trois derniers champs (RAPPORT.md §102, lot 1C) sont optionnels : le contrat HTTP et les
/// doublures de test restent valides ; la lecture locale les renseigne. Les valeurs ne contiennent jamais de secret (aucun mot de passe, aucun hash).</summary>
/// <param name="UtilisateurId">L'auteur (pour filtrer), ou null si l'appelant ne le fournit pas.</param>
/// <param name="AnciennesValeurs">JSON « {"Clé":"Valeur"} » avant le changement (ou l'ancien format « Clé=Valeur;Clé=Valeur » pour une entrée antérieure au 2026-10-17), ou null.</param>
/// <param name="NouvellesValeurs">JSON « {"Clé":"Valeur"} » après le changement (ou l'ancien format « Clé=Valeur;Clé=Valeur » pour une entrée antérieure au 2026-10-17), ou null.</param>
public sealed record JournalAuditEntreeApiDto(
    Guid Id, DateTime Horodatage, string NomUtilisateur, string Action, string? Module, string? TypeEntite,
    Guid? UtilisateurId = null, string? AnciennesValeurs = null, string? NouvellesValeurs = null);

/// <summary>Appelle les endpoints de lecture du journal d'audit de l'Api GénieSchool.</summary>
public sealed class ServiceJournalAudit : ServiceApiBase, IJournalAuditRepository
{
    public async Task<IReadOnlyList<JournalAuditEntreeApiDto>> ObtenirJournalAuditAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/journal-audit");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<JournalAuditEntreeApiDto>>(cancellationToken: ct) ?? [];
    }

    // Le serveur ne fournit ni filtre, ni pagination, ni valeurs (Phase 2 du §102, avec Sidikou) : le client lit le journal en LOCAL (ServiceJournalAuditLocal),
    // ce service HTTP n'est pas utilisé à l'exécution. Un refus explicite vaut mieux qu'une page fausse construite à partir de la liste complète.
    public Task<PageJournal> ObtenirPageAsync(FiltreJournal filtre, int page, int taillePage, CancellationToken ct) =>
        throw new NotSupportedException("La lecture filtrée du journal n'existe que sur le poste (SQLite).");

    public Task<OptionsFiltreJournal> ObtenirOptionsFiltreAsync(CancellationToken ct) =>
        throw new NotSupportedException("La lecture filtrée du journal n'existe que sur le poste (SQLite).");
}
