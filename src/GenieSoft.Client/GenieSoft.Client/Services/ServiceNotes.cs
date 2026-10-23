using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Une note telle que renvoyée par GET /api/notes. <paramref name="Neutralisee"/> : elle reste visible mais ne compte plus (RAPPORT.md §120),
/// pour le motif <paramref name="MotifNeutralisation"/>.</summary>
public sealed record NoteApiDto(
    Guid Id, Guid EvaluationId, Guid EleveId, decimal? Valeur, bool Absent, bool Neutralisee = false, string? MotifNeutralisation = null);

/// <summary>Une note du lot à enregistrer (voir <see cref="INoteRepository.EnregistrerNotesLotAsync"/>).</summary>
public sealed record NoteLotItemApiRequest(Guid EvaluationId, Guid EleveId, decimal? Valeur, bool Absent);

/// <summary>Corps de la requête POST /api/notes.</summary>
public sealed record CreerNoteApiRequest(Guid EvaluationId, Guid EleveId, decimal? Valeur, bool Absent);

/// <summary>Corps de la requête POST /api/notes/{id}/modifier.</summary>
public sealed record ModifierNoteApiRequest(decimal? NouvelleValeur, bool Absent, string? Motif);

/// <summary>Appelle les endpoints de gestion des notes de l'Api GénieSchool.</summary>
public sealed class ServiceNotes : ServiceApiBase, INoteRepository
{
    /// <summary>Liste les notes de l'établissement du poste courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<NoteApiDto>> ObtenirNotesAsync(CancellationToken ct)
    {
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, "api/notes");
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<NoteApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Enregistre une note pour un élève dans une évaluation.</summary>
    /// <param name="requete">Les données de la note à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<Guid> CreerNoteAsync(CreerNoteApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/notes");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<Guid>(cancellationToken: ct);
    }

    /// <summary>Modifie une note existante.</summary>
    /// <param name="id">Identifiant de la note à modifier.</param>
    /// <param name="requete">Les nouvelles données de la note.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task ModifierNoteAsync(Guid id, ModifierNoteApiRequest requete, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/notes/{id}/modifier");
        httpRequete.Content = JsonContent.Create(requete);
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    /// <summary>Enregistre plusieurs notes en une seule opération (grille de saisie) — crée
    /// celles qui n'existent pas encore, modifie celles qui existent déjà.</summary>
    /// <param name="notes">La liste des notes à créer ou mettre à jour.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task EnregistrerNotesLotAsync(IReadOnlyList<NoteLotItemApiRequest> notes, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/notes/lot");
        httpRequete.Content = JsonContent.Create(new { Notes = notes });
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
