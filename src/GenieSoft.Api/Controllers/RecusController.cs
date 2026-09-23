using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Recus.Commands.AnnulerRecu;
using GenieSoft.Application.Recus.Queries.ObtenirRecus;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les reçus de paiement des frais de scolarité.</summary>
[ApiController]
[Route("api/recus")]
public sealed class RecusController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="RecusController"/>.</summary>
    public RecusController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les reçus de l'établissement courant. Requiert la permission de consultation.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des reçus correspondants.</returns>
    [HttpGet]
    [RequierPermission("recu.consulter")]
    public async Task<ActionResult<IReadOnlyList<RecuDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirRecusQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Annule un reçu existant. Retourne 404 si le reçu n'existe pas dans l'établissement courant. Requiert la permission d'annulation.</summary>
    /// <param name="id">Identifiant du reçu à annuler.</param>
    /// <param name="requete">Le motif d'annulation du reçu.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost("{id:guid}/annuler")]
    [RequierPermission("recu.annuler")]
    public async Task<IActionResult> Annuler(Guid id, AnnulerRecuRequeteApi requete, CancellationToken ct)
    {
        var commande = new AnnulerRecuCommand(_utilisateurCourant.EtablissementId!.Value, id, requete.MotifAnnulation, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour annuler un reçu.</summary>
/// <param name="MotifAnnulation">Raison de l'annulation du reçu.</param>
public sealed record AnnulerRecuRequeteApi(string MotifAnnulation);
