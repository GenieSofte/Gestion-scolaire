using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Reproduit GenieSoft.Domain.Enums.StatutEvaluation (même ordre :
/// la sérialisation Json par défaut de l'Api est numérique).</summary>
public enum StatutEvaluationApi
{
    Brouillon,
    Soumise,
    Validee,
}

/// <summary>Une évaluation telle que renvoyée par GET /api/evaluations. <paramref name="Annulee"/> : elle reste visible mais ne compte plus
/// (RAPPORT.md §120), pour le motif <paramref name="MotifAnnulation"/>.</summary>
public sealed record EvaluationApiDto(
    Guid Id, Guid PeriodeId, Guid ClasseId, Guid MatiereId, Guid EnseignantId, Guid TypeEvaluationId,
    string Nom, DateTime DateEvaluation, decimal? NoteMaximale, decimal? Coefficient, StatutEvaluationApi Statut,
    bool Annulee = false, string? MotifAnnulation = null);

/// <summary>Corps de la requête POST /api/evaluations.</summary>
public sealed record CreerEvaluationApiRequest(
    Guid PeriodeId, Guid ClasseId, Guid MatiereId, Guid EnseignantId, Guid TypeEvaluationId,
    string Nom, DateTime DateEvaluation, decimal? NoteMaximale, decimal? Coefficient);

/// <summary>Corps de la requête PUT /api/evaluations/{id}.</summary>
public sealed record ModifierEvaluationApiRequest(string Nom, DateTime DateEvaluation, decimal? NoteMaximale, decimal? Coefficient);

/// <summary>Appelle les endpoints de gestion des évaluations de l'Api GénieSchool.</summary>
public sealed class ServiceEvaluations : ServiceApiBase, IEvaluationRepository
{
    /// <summary>Liste les évaluations de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<EvaluationApiDto>> ObtenirEvaluationsAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/evaluations");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<EvaluationApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Crée une nouvelle évaluation.</summary>
    /// <param name="requete">Les données de l'évaluation à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'évaluation créée.</returns>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerEvaluationAsync(CreerEvaluationApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/evaluations");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    /// <summary>Modifie une évaluation en brouillon.</summary>
    /// <param name="evaluationId">Identifiant de l'évaluation à modifier.</param>
    /// <param name="requete">Les nouvelles données de l'évaluation.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ModifierEvaluationAsync(Guid evaluationId, ModifierEvaluationApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Put, $"api/evaluations/{evaluationId}");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    /// <summary>Soumet une évaluation en brouillon (première étape avant validation).</summary>
    /// <param name="evaluationId">Identifiant de l'évaluation à soumettre.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task SoumettreEvaluationAsync(Guid evaluationId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/evaluations/{evaluationId}/soumettre");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    /// <summary>Valide une évaluation soumise — ses notes entrent alors dans le calcul des moyennes
    /// et ne peuvent plus être modifiées.</summary>
    /// <param name="evaluationId">Identifiant de l'évaluation à valider.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ValiderEvaluationAsync(Guid evaluationId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/evaluations/{evaluationId}/valider");
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
