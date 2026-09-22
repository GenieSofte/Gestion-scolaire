using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Une entrée du journal d'audit telle que renvoyée par GET /api/journal-audit.</summary>
public sealed record JournalAuditEntreeApiDto(Guid Id, DateTime Horodatage, string NomUtilisateur, string Action, string? Module, string? TypeEntite);

/// <summary>Appelle les endpoints de lecture du journal d'audit de l'Api GénieSoft.</summary>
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
}
