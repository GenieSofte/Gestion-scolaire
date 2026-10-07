using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.ModesPaiement.Commands.ArchiverModePaiement;
using GenieSoft.Application.ModesPaiement.Commands.CreerModePaiement;
using GenieSoft.Application.ModesPaiement.Queries.ObtenirModesPaiement;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les modes de paiement des frais scolaires de l'établissement.</summary>
[ApiController]
[Route("api/modes-paiement")]
public sealed class ModesPaiementController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="ModesPaiementController"/>.</summary>
    public ModesPaiementController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les modes de paiement de l'établissement courant. Requiert la permission "mode_paiement.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des modes de paiement correspondants.</returns>
    [HttpGet]
    [RequierPermission("mode_paiement.consulter")]
    public async Task<ActionResult<IReadOnlyList<ModePaiementDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirModesPaiementQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre un nouveau mode de paiement. Requiert la permission "mode_paiement.creer".</summary>
    /// <param name="requete">Les données du mode de paiement à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du mode de paiement créé.</returns>
    [HttpPost]
    [RequierPermission("mode_paiement.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerModePaiementRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerModePaiementCommand(requete.Code, requete.Libelle, Systeme: false, _utilisateurCourant.EtablissementId!.Value);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Archive (supprime logiquement) un mode de paiement personnalisé de l'établissement
    /// courant. Un mode système ne peut pas être archivé. Requiert la permission "mode_paiement.archiver".</summary>
    /// <param name="id">Identifiant du mode de paiement à archiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpDelete("{id:guid}")]
    [RequierPermission("mode_paiement.archiver")]
    public async Task<IActionResult> Archiver(Guid id, CancellationToken ct)
    {
        var commande = new ArchiverModePaiementCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer un nouveau mode de paiement.</summary>
/// <param name="Code">Code d'identification du mode de paiement (ex. "ESPECE", "CHEQUE", "VIREMENT").</param>
/// <param name="Libelle">Libellé ou nom du mode de paiement.</param>
public sealed record CreerModePaiementRequeteApi(string Code, string Libelle);
