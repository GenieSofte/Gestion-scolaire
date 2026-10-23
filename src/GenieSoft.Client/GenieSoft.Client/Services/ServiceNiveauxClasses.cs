using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Un niveau de classe tel que renvoyé par GET /api/niveaux-classes.</summary>
/// <param name="ModeleBulletinId">Famille du modèle de bulletin de ce niveau ; null = modèle par défaut de l'établissement.</param>
public sealed record NiveauClasseApiDto(Guid Id, string Nom, CycleApi Cycle, TypeExamenApi? TypeExamenAssocie = null, Guid? ModeleBulletinId = null)
{
    /// <summary>Libellé affiché dans les listes (Paramètres) : le nom seul,
    /// suffixé de l'examen associé quand il y en a un — évite une colonne
    /// dédiée pour une information secondaire.</summary>
    public string LibelleAffiche => TypeExamenAssocie is null ? Nom : $"{Nom} · {LibellesTypeExamen.Pour(TypeExamenAssocie.Value)}";
}

/// <summary>Corps de la requête POST /api/niveaux-classes.</summary>
public sealed record CreerNiveauClasseApiRequest(string Nom, CycleApi Cycle, TypeExamenApi? TypeExamenAssocie = null);

/// <summary>Corps de la requête PUT /api/niveaux-classes/{id}.</summary>
public sealed record ModifierNiveauClasseApiRequest(string Nom, TypeExamenApi? TypeExamenAssocie = null);

/// <summary>Appelle les endpoints de gestion des niveaux de classe de l'Api GénieSchool.</summary>
public sealed class ServiceNiveauxClasses : ServiceApiBase, INiveauClasseRepository
{
    /// <summary>Liste les niveaux de classe disponibles pour l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<NiveauClasseApiDto>> ObtenirNiveauxClassesAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/niveaux-classes");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<NiveauClasseApiDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<Guid> CreerNiveauClasseAsync(CreerNiveauClasseApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/niveaux-classes");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    public async Task ModifierNiveauClasseAsync(Guid niveauClasseId, ModifierNiveauClasseApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Put, $"api/niveaux-classes/{niveauClasseId}");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    public async Task ArchiverNiveauClasseAsync(Guid niveauClasseId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Delete, $"api/niveaux-classes/{niveauClasseId}");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
