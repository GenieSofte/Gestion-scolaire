using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.CoefficientsMatiere.Commands.CreerCoefficientMatiere;
using GenieSoft.Application.CoefficientsMatiere.Queries.ObtenirCoefficientsMatiere;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les coefficients des matières pour les classes et années scolaires.</summary>
[ApiController]
[Route("api/coefficients-matiere")]
public sealed class CoefficientsMatiereController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="CoefficientsMatiereController"/>.</summary>
    public CoefficientsMatiereController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les coefficients de matière de l'établissement courant. Requiert la permission "coefficient_matiere.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des coefficients de matière.</returns>
    [HttpGet]
    [RequierPermission("coefficient_matiere.consulter")]
    public async Task<ActionResult<IReadOnlyList<CoefficientMatiereDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirCoefficientsMatiereQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Crée un nouveau coefficient de matière pour une classe et une année scolaire. Requiert la permission "coefficient_matiere.creer".</summary>
    /// <param name="requete">Les données du coefficient de matière à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du coefficient de matière créé.</returns>
    [HttpPost]
    [RequierPermission("coefficient_matiere.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerCoefficientMatiereRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerCoefficientMatiereCommand(_utilisateurCourant.EtablissementId!.Value, requete.MatiereId,
            requete.NiveauClasseId, requete.AnneeScolaireId, requete.Coefficient);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer un coefficient de matière.</summary>
/// <param name="MatiereId">Identifiant de la matière.</param>
/// <param name="NiveauClasseId">Identifiant du niveau de classe.</param>
/// <param name="AnneeScolaireId">Identifiant de l'année scolaire.</param>
/// <param name="Coefficient">Valeur du coefficient (poids de la matière).</param>
public sealed record CreerCoefficientMatiereRequeteApi(Guid MatiereId, Guid NiveauClasseId, Guid AnneeScolaireId, decimal Coefficient);
