using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.Services;

/// <summary>Un type de frais tel que renvoyé par GET /api/types-frais. EstArchive (2026-10-06,
/// audit dédié à "Assigner des frais") : reflète TypeFrais.EstSupprime côté Domain — un type
/// archivé reste dans cette liste (résolution des noms des échéanciers existants qui le
/// référencent encore) mais doit être exclu de tout sélecteur de création.</summary>
public sealed record TypeFraisApiDto(Guid Id, string Nom, string? Code, bool Obligatoire, bool Recurrent, decimal? MontantDefaut, bool Systeme, Guid? EtablissementId, bool EstArchive = false);

/// <summary>Les périodes où se paie un type de frais : toutes pour un type payé à chaque période ; la (les) période(s) annuelle(s) pour un type payé
/// une seule fois par an — à défaut de période annuelle, la première par ordre alphabétique, pour que ce type ait toujours une place.</summary>
public static class PeriodesDuType
{
    public static IReadOnlyList<PeriodeFraisApiDto> Pour(TypeFraisApiDto type, IEnumerable<PeriodeFraisApiDto> periodes)
    {
        var liste = periodes.ToList();
        if (type.Recurrent)
            return liste;

        var annuelles = liste.Where(p => ReglesPeriodeFrais.EstAnnuelle(p.Code, p.Libelle)).ToList();
        return annuelles.Count > 0 ? annuelles : liste.OrderBy(p => p.Libelle, StringComparer.CurrentCultureIgnoreCase).Take(1).ToList();
    }

    public static bool Contient(TypeFraisApiDto type, IEnumerable<PeriodeFraisApiDto> periodes, Guid periodeId) =>
        Pour(type, periodes).Any(p => p.Id == periodeId);
}

/// <summary>Corps de la requête POST /api/types-frais.</summary>
public sealed record CreerTypeFraisApiRequest(string Nom, string? Code, bool Obligatoire, bool Recurrent, decimal? MontantDefaut);

/// <summary>Appelle les endpoints de gestion des types de frais de l'Api GénieSchool.</summary>
public sealed class ServiceTypesFrais : ServiceApiBase, ITypeFraisRepository
{
    /// <summary>Liste les types de frais disponibles (système + propres à l'établissement du poste courant).</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<TypeFraisApiDto>> ObtenirTypesFraisAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/types-frais");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<TypeFraisApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Crée un nouveau type de frais pour l'établissement du poste courant.</summary>
    /// <param name="requete">Les données du type de frais à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerTypeFraisAsync(CreerTypeFraisApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/types-frais");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    /// <summary>Archive un type de frais personnalisé.</summary>
    /// <param name="id">Identifiant du type de frais à archiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête (ex. type système).</exception>
    public async Task ArchiverTypeFraisAsync(Guid id, CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Delete, $"api/types-frais/{id}");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    // Renommer et restaurer n'ont pas encore de point d'accès REST (RAPPORT.md §100, Phase 2) : ils ne s'exécutent que sur le poste, via
    // ServiceTypesFraisLocal — le seul enregistré au conteneur. Ce service HTTP ne l'est plus et ne reste là que pour le contrat.
    public Task RenommerTypeFraisAsync(Guid id, string nom, CancellationToken ct) =>
        throw new AppelApiEchoueException("Cette opération n'est disponible que sur le poste.");

    public Task RestaurerTypeFraisAsync(Guid id, CancellationToken ct) =>
        throw new AppelApiEchoueException("Cette opération n'est disponible que sur le poste.");

    public Task DefinirRecurrenceTypeFraisAsync(Guid id, bool recurrent, CancellationToken ct) =>
        throw new AppelApiEchoueException("Cette opération n'est disponible que sur le poste.");
}
