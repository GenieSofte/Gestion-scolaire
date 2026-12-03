using GenieSoft.Domain.Regles;
using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.PeriodesFrais.Commands.ArchiverPeriodeFrais;
using GenieSoft.Application.PeriodesFrais.Commands.CreerPeriodeFrais;
using GenieSoft.Application.PeriodesFrais.Queries.ObtenirPeriodesFrais;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les périodes de collecte des frais de scolarité.</summary>
[ApiController]
[Route("api/periodes-frais")]
public sealed class PeriodesFraisController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="PeriodesFraisController"/>.</summary>
    public PeriodesFraisController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les périodes de frais de l'établissement courant. Requiert la permission de consultation.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des périodes de frais correspondantes.</returns>
    [HttpGet]
    [RequierPermission("periode_frais.consulter")]
    public async Task<ActionResult<IReadOnlyList<PeriodeFraisDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirPeriodesFraisQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Crée une nouvelle période de frais pour l'établissement courant. Requiert la permission de création.</summary>
    /// <param name="requete">Les données de la période de frais à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de la période de frais créée.</returns>
    [HttpPost]
    [RequierPermission("periode_frais.creer")]
    [RequierPermission(DroitsFrais.Parametrer)] // Finances, Travail 2 : en plus du droit de la route
    public async Task<ActionResult<Guid>> Creer(CreerPeriodeFraisRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerPeriodeFraisCommand(requete.Code, requete.Libelle, Systeme: false, _utilisateurCourant.EtablissementId!.Value);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Archive (supprime logiquement) une période de frais personnalisée de l'établissement
    /// courant. Une période système ne peut pas être archivée. Requiert la permission "periode_frais.archiver".</summary>
    /// <param name="id">Identifiant de la période de frais à archiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpDelete("{id:guid}")]
    [RequierPermission("periode_frais.archiver")]
    [RequierPermission(DroitsFrais.Parametrer)] // Finances, Travail 2 : en plus du droit de la route
    public async Task<IActionResult> Archiver(Guid id, CancellationToken ct)
    {
        var commande = new ArchiverPeriodeFraisCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer une période de frais.</summary>
/// <param name="Code">Code unique identifiant la période de frais.</param>
/// <param name="Libelle">Libellé lisible de la période de frais.</param>
public sealed record CreerPeriodeFraisRequeteApi(string Code, string Libelle);
