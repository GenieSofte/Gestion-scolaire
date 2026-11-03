using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Une dépense telle que renvoyée par GET /api/depenses.</summary>
public sealed record DepenseApiDto(
    Guid Id, Guid CategorieDepenseId, Guid ModePaiementId, decimal Montant, DateTime DateDepense,
    string Fournisseur, string? ReferenceFacture, string? CheminJustificatif, string? Description,
    Guid? EnregistrePar, bool Annulee, string? MotifAnnulation,
    Guid? EnseignantId = null, DateTime? MoisPaye = null, decimal? NombreHeures = null);

/// <summary>Corps de la requête POST /api/depenses.</summary>
public sealed record CreerDepenseApiRequest(
    Guid CategorieDepenseId, Guid ModePaiementId, decimal Montant, DateTime DateDepense,
    string Fournisseur, string? ReferenceFacture, string? CheminJustificatif, string? Description);

/// <summary>Appelle les endpoints de gestion des dépenses de l'Api GénieSchool.</summary>
public sealed class ServiceDepenses : ServiceApiBase, IDepenseRepository
{
    public async Task<IReadOnlyList<DepenseApiDto>> ObtenirDepensesAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/depenses");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<DepenseApiDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<Guid> CreerDepenseAsync(CreerDepenseApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/depenses");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    public async Task AnnulerDepenseAsync(Guid id, string motifAnnulation, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/depenses/{id}/annuler");
        httpRequete.Content = JsonContent.Create(new { MotifAnnulation = motifAnnulation });
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
