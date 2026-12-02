using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Remboursements.Commands.CreerRemboursement;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Rembourse le crédit d'un élève. En ligne seulement : la synchronisation hors ligne refuse les remboursements.</summary>
[ApiController]
[Route("api/remboursements")]
public sealed class RemboursementsController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="RemboursementsController"/>.</summary>
    public RemboursementsController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Enregistre un remboursement, jamais au-delà du crédit de l'élève. Requiert la permission frais.rembourser.</summary>
    /// <param name="requete">L'élève, le montant, le motif, le mode et le numéro de pièce.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du remboursement.</returns>
    [HttpPost]
    [RequierPermission("frais.rembourser")]
    public async Task<ActionResult<Guid>> Creer(CreerRemboursementRequeteApi requete, CancellationToken ct)
    {
        var id = await _mediateur.Send(new CreerRemboursementCommand(_utilisateurCourant.EtablissementId!.Value, requete.EleveId, requete.Montant,
            requete.Motif, requete.DateRemboursement, requete.ModePaiementId, requete.NumeroPiece, _utilisateurCourant.UtilisateurId), ct);
        return Ok(id);
    }
}

/// <summary>Données d'un remboursement.</summary>
public sealed record CreerRemboursementRequeteApi(
    Guid EleveId, decimal Montant, string? Motif, DateTime DateRemboursement, Guid ModePaiementId, string? NumeroPiece);
