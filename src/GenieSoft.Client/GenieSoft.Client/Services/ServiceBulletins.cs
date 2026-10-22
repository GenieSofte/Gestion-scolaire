using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Reproduit GenieSoft.Domain.Enums.StatutBulletin (même ordre :
/// la sérialisation Json par défaut de l'Api est numérique).</summary>
public enum StatutBulletinApi
{
    Genere,
    Publie,
    Corrige,
}

/// <summary>Une ligne de matière d'un bulletin (voir GET /api/bulletins).</summary>
public sealed record LigneBulletinApiDto(
    Guid Id, Guid? MatiereId, string NomMatiere, decimal? Coefficient, string? NomEnseignant,
    decimal? MoyenneEleve, decimal? MoyenneClasse, int? RangMatiere, string? Appreciation);

/// <summary>La synthèse générale d'un bulletin (voir GET /api/bulletins).</summary>
public sealed record SyntheseBulletinApiDto(
    Guid Id, decimal? MoyenneGenerale, decimal? MoyenneClasse, int? Rang, int? EffectifClasse,
    string? CommentaireDirection, string? Decision);

/// <summary>Un bulletin tel que renvoyé par GET /api/bulletins. GabaritBulletinId (Point 2 de
/// l'audit, rendu piloté par gabarit) : nullable — absent sur tout bulletin généré avant
/// l'introduction de ce champ, voir Domain.Entities.Bulletin.GabaritBulletinId.</summary>
public sealed record BulletinApiDto(
    Guid Id, Guid InscriptionId, Guid PeriodeId, Guid EleveId, Guid ClasseId, int Version, StatutBulletinApi Statut,
    IReadOnlyList<LigneBulletinApiDto> Lignes, SyntheseBulletinApiDto? Synthese, Guid? GabaritBulletinId = null);

/// <summary>Appelle les endpoints de gestion des bulletins de l'Api GénieSchool.</summary>
public sealed class ServiceBulletins : ServiceApiBase, IBulletinRepository
{
    /// <summary>Liste les bulletins de l'établissement du poste courant, filtrés par classe, période et/ou élève si précisés.</summary>
    /// <param name="classeId">Identifiant de la classe pour filtrer (optionnel).</param>
    /// <param name="periodeId">Identifiant de la période pour filtrer (optionnel).</param>
    /// <param name="eleveId">Identifiant de l'élève pour filtrer (optionnel).</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task<IReadOnlyList<BulletinApiDto>> ObtenirBulletinsAsync(Guid? classeId, Guid? periodeId, Guid? eleveId, CancellationToken ct)
    {
        var parametres = new List<string>();
        if (classeId is { } idClasse) parametres.Add($"classeId={idClasse}");
        if (periodeId is { } idPeriode) parametres.Add($"periodeId={idPeriode}");
        if (eleveId is { } idEleve) parametres.Add($"eleveId={idEleve}");
        var chemin = parametres.Count > 0 ? $"api/bulletins?{string.Join('&', parametres)}" : "api/bulletins";
        using var requete = CreerRequeteAuthentifiee(HttpMethod.Get, chemin);
        using var reponse = await Http.SendAsync(requete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));

        return await reponse.Content.ReadFromJsonAsync<IReadOnlyList<BulletinApiDto>>(cancellationToken: ct) ?? [];
    }

    /// <summary>Génère les bulletins de tous les élèves d'une classe pour une période
    /// (les synthèses de période doivent déjà exister — voir <see cref="ISynthesePeriodeRepository"/>).</summary>
    /// <param name="classeId">Identifiant de la classe.</param>
    /// <param name="periodeId">Identifiant de la période de notation.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task GenererBulletinsAsync(Guid classeId, Guid periodeId, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, "api/bulletins/generer");
        httpRequete.Content = JsonContent.Create(new { ClasseId = classeId, PeriodeId = periodeId });
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }

    /// <summary>Publie un bulletin déjà généré.</summary>
    /// <param name="bulletinId">Identifiant du bulletin à publier.</param>
    /// <param name="commentaireDirection">Commentaire optionnel de la direction.</param>
    /// <param name="decision">Décision optionnelle (ex. "Admis", "Redoublement").</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <exception cref="AppelApiEchoueException">L'Api a refusé ou échoué la requête.</exception>
    public async Task PublierBulletinAsync(Guid bulletinId, string? commentaireDirection, string? decision, CancellationToken ct)
    {
        using var httpRequete = CreerRequeteAuthentifiee(HttpMethod.Post, $"api/bulletins/{bulletinId}/publier");
        httpRequete.Content = JsonContent.Create(new { CommentaireDirection = commentaireDirection, Decision = decision });
        using var reponse = await Http.SendAsync(httpRequete, ct);

        if (!reponse.IsSuccessStatusCode)
            throw new AppelApiEchoueException(await LireMessageErreurAsync(reponse, ct));
    }
}
