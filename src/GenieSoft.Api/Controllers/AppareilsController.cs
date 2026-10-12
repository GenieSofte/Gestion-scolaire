using GenieSoft.Api.Authorization;
using GenieSoft.Application.Appareils.Commands.CreerAppareil;
using GenieSoft.Application.Appareils.Queries.ObtenirAppareils;
using GenieSoft.Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les appareils scolaires de l'établissement.</summary>
[ApiController]
[Route("api/appareils")]
public sealed class AppareilsController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="AppareilsController"/>.</summary>
    public AppareilsController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les appareils de l'établissement courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des appareils scolaires.</returns>
    [HttpGet]
    [RequierPermission("appareil.consulter")]
    public async Task<ActionResult<IReadOnlyList<AppareilDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirAppareilsQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Crée un nouvel appareil scolaire.</summary>
    /// <param name="requete">Les données de l'appareil à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'appareil créé.</returns>
    [HttpPost]
    [RequierPermission("appareil.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerAppareilRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerAppareilCommand(requete.AppareilId, _utilisateurCourant.EtablissementId!.Value, requete.NomAppareil, requete.TypeAppareil);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer un appareil scolaire.</summary>
/// <param name="AppareilId">Identifiant de l'appareil, déjà généré côté client (réutilisé tel quel, jamais régénéré côté serveur). Idempotent : un appel répété avec le même identifiant ne crée pas de doublon.</param>
/// <param name="NomAppareil">Nom de l'appareil.</param>
/// <param name="TypeAppareil">Type ou catégorie de l'appareil (ex. "vidéoprojecteur", "tableau interactif").</param>
public sealed record CreerAppareilRequeteApi(Guid AppareilId, string NomAppareil, string TypeAppareil);
