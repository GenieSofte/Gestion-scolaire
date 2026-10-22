using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Cycle pédagogique d'une classe. L'ordre DOIT rester identique à
/// GenieSoft.Domain.Enums.Cycle (System.Text.Json sérialise les enums comme
/// des entiers par défaut).</summary>
public enum CycleApi
{
    Primaire,
    College,
    Lycee,

    /// <summary>Toujours en dernière position, pour la même raison que
    /// GenieSoft.Domain.Enums.Cycle (voir son commentaire) : un ajout au
    /// milieu décalerait les valeurs numériques déjà sérialisées.</summary>
    Prescolaire,
}

/// <summary>Type d'enseignement d'une classe. L'ordre DOIT rester identique à
/// GenieSoft.Domain.Enums.TypeEnseignement.</summary>
public enum TypeEnseignementApi
{
    General,
    Professionnel,
}

/// <summary>Une classe telle que renvoyée par GET /api/classes (voir backend/README.md, section Classes).</summary>
public sealed record ClasseApiDto(
    Guid Id, string Nom, Guid NiveauClasseId, Guid? FiliereId, Guid AnneeScolaireId,
    int? Capacite, CycleApi Cycle, TypeEnseignementApi TypeEnseignement, string? Salle, bool EstSupprime = false);

/// <summary>Corps de la requête POST /api/classes (voir backend/README.md, section Classes).</summary>
public sealed record CreerClasseApiRequest(
    string Nom, Guid NiveauClasseId, Guid AnneeScolaireId,
    CycleApi Cycle, TypeEnseignementApi TypeEnseignement, Guid? FiliereId, int? Capacite, string? Salle);

/// <summary>Corps de la requête PUT /api/classes/{id}. Niveau, année scolaire,
/// filière et type d'enseignement n'en font pas partie : attributs
/// structurels, pas descriptifs (voir Classe.Modifier côté domaine).</summary>
public sealed record ModifierClasseApiRequest(string Nom, CycleApi Cycle, int? Capacite, string? Salle);

/// <summary>Corps de la requête POST /api/classes/dupliquer-annee (Point 7.4 de l'audit).</summary>
public sealed record DupliquerAnneeApiRequest(Guid AnneeSourceId, Guid AnneeCibleId);

/// <summary>Appelle les endpoints de gestion des classes de l'Api GénieSoft.</summary>
public sealed class ServiceClasses : ServiceApiBase, IClasseRepository
{
    /// <summary>Liste les classes de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/classes");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<ClasseApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Crée une nouvelle classe dans l'établissement du poste courant.</summary>
    /// <param name="requete">Les données de la classe à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de la classe créée.</returns>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/classes");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    /// <summary>Modifie une classe existante (nom, cycle, effectif maximum, salle habituelle).</summary>
    /// <param name="classeId">Identifiant de la classe à modifier.</param>
    /// <param name="requete">Les données mises à jour de la classe.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Put, $"api/classes/{classeId}");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    /// <summary>Archive (supprime logiquement) une classe.</summary>
    /// <param name="classeId">Identifiant de la classe à archiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ArchiverClasseAsync(Guid classeId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Delete, $"api/classes/{classeId}");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    /// <summary>Annule l'archivage d'une classe.</summary>
    /// <param name="classeId">Identifiant de la classe à réactiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ReactiverClasseAsync(Guid classeId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/classes/{classeId}/reactiver");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

        // TODO Point 7.4 — à implémenter par l'équipe
    public Task<IReadOnlyList<Guid>> DupliquerAnneeAsync(
        Guid sourceAnneeId, Guid cibleAnneeId, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<Guid>>(Array.Empty<Guid>());
}
