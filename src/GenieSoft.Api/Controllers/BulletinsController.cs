using GenieSoft.Api.Authorization;
using GenieSoft.Application.Bulletins.Commands.GenererBulletins;
using GenieSoft.Application.Bulletins.Commands.PublierBulletin;
using GenieSoft.Application.Bulletins.Queries.ObtenirBulletins;
using GenieSoft.Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les bulletins scolaires des élèves.</summary>
[ApiController]
[Route("api/bulletins")]
public sealed class BulletinsController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="BulletinsController"/>.</summary>
    public BulletinsController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les bulletins de l'établissement courant avec filtres optionnels par classe, période ou élève.</summary>
    /// <param name="classeId">Identifiant de la classe pour filtrer les résultats (optionnel).</param>
    /// <param name="periodeId">Identifiant de la période pour filtrer les résultats (optionnel).</param>
    /// <param name="eleveId">Identifiant de l'élève pour filtrer les résultats (optionnel).</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des bulletins correspondants aux filtres.</returns>
    [HttpGet]
    [RequierPermission("bulletin.consulter")]
    public async Task<ActionResult<IReadOnlyList<BulletinDto>>> ObtenirListe(
        [FromQuery] Guid? classeId, [FromQuery] Guid? periodeId, [FromQuery] Guid? eleveId, CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirBulletinsQuery(_utilisateurCourant.EtablissementId!.Value, classeId, periodeId, eleveId), ct);
        return Ok(resultat);
    }

    /// <summary>Génère les bulletins pour tous les élèves d'une classe pour une période donnée.</summary>
    /// <param name="requete">Les données de génération (classe et période).</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Pas de contenu en cas de succès.</returns>
    [HttpPost("generer")]
    [RequierPermission("bulletin.generer")]
    public async Task<IActionResult> Generer(GenererBulletinsRequeteApi requete, CancellationToken ct)
    {
        var commande = new GenererBulletinsCommand(_utilisateurCourant.EtablissementId!.Value, requete.ClasseId, requete.PeriodeId, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Publie un bulletin existant avec commentaire de direction et décision. Retourne 404 si le bulletin n'existe pas dans l'établissement courant.</summary>
    /// <param name="id">Identifiant du bulletin à publier.</param>
    /// <param name="requete">Les données de publication (commentaire et décision).</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Pas de contenu en cas de succès.</returns>
    [HttpPost("{id:guid}/publier")]
    [RequierPermission("bulletin.publier")]
    public async Task<IActionResult> Publier(Guid id, PublierBulletinRequeteApi requete, CancellationToken ct)
    {
        var commande = new PublierBulletinCommand(_utilisateurCourant.EtablissementId!.Value, id, requete.CommentaireDirection, requete.Decision);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour générer des bulletins.</summary>
/// <param name="ClasseId">Identifiant de la classe concernée.</param>
/// <param name="PeriodeId">Identifiant de la période de notation.</param>
public sealed record GenererBulletinsRequeteApi(Guid ClasseId, Guid PeriodeId);

/// <summary>Corps de la requête pour publier un bulletin.</summary>
/// <param name="CommentaireDirection">Commentaire optionnel de la direction sur le bulletin.</param>
/// <param name="Decision">Décision optionnelle (ex. "admis", "redoublement", "passage conditionnel").</param>
public sealed record PublierBulletinRequeteApi(string? CommentaireDirection, string? Decision);
