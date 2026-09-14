using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Paiements.Commands.CreerPaiement;
using GenieSoft.Application.Paiements.Queries.ObtenirPaiements;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les paiements des frais de scolarité des élèves.</summary>
[ApiController]
[Route("api/paiements")]
public sealed class PaiementsController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="PaiementsController"/>.</summary>
    public PaiementsController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les paiements de l'établissement courant. Requiert la permission de consultation.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des paiements correspondants.</returns>
    [HttpGet]
    [RequierPermission("paiement.consulter")]
    public async Task<ActionResult<IReadOnlyList<PaiementDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirPaiementsQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre un nouveau paiement pour un élève. Retourne 404 si l'élève ou l'échéancier n'existe pas dans l'établissement courant. Requiert la permission de création.</summary>
    /// <param name="requete">Les données du paiement à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du paiement créé.</returns>
    [HttpPost]
    [RequierPermission("paiement.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerPaiementRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerPaiementCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.EleveId, requete.EcheancierId, requete.Montant, requete.DatePaiement,
            requete.ModePaiementId, requete.ReferenceTransaction, requete.NumeroRecu, requete.MotifRecu, _utilisateurCourant.UtilisateurId);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer un paiement.</summary>
/// <param name="EleveId">Identifiant de l'élève concerné.</param>
/// <param name="EcheancierId">Identifiant de l'échéancier lié à ce paiement.</param>
/// <param name="Montant">Montant du paiement en devise de l'établissement.</param>
/// <param name="DatePaiement">Date du paiement effectué.</param>
/// <param name="ModePaiementId">Identifiant du mode de paiement utilisé.</param>
/// <param name="ReferenceTransaction">Référence de la transaction (optionnel).</param>
/// <param name="NumeroRecu">Numéro du reçu émis pour ce paiement.</param>
/// <param name="MotifRecu">Motif du paiement (optionnel).</param>
public sealed record CreerPaiementRequeteApi(
    Guid EleveId, Guid EcheancierId, decimal Montant, DateTime DatePaiement, Guid ModePaiementId,
    string? ReferenceTransaction, string NumeroRecu, string? MotifRecu);
