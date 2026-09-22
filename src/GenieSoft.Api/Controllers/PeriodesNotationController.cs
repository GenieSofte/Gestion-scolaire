using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.PeriodesNotation.Commands.ArchiverPeriodeNotation;
using GenieSoft.Application.PeriodesNotation.Commands.CreerPeriodeNotation;
using GenieSoft.Application.PeriodesNotation.Commands.ModifierPeriodeNotation;
using GenieSoft.Application.PeriodesNotation.Queries.ObtenirPeriodesNotation;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les périodes de notation durant l'année scolaire.</summary>
[ApiController]
[Route("api/periodes-notation")]
public sealed class PeriodesNotationController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="PeriodesNotationController"/>.</summary>
    public PeriodesNotationController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les périodes de notation de l'établissement courant. Requiert la permission de consultation.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des périodes de notation correspondantes.</returns>
    [HttpGet]
    [RequierPermission("periode_notation.consulter")]
    public async Task<ActionResult<IReadOnlyList<PeriodeNotationDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirPeriodesNotationQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Crée une nouvelle période de notation pour une année scolaire. Retourne 404 si l'année scolaire n'existe pas dans l'établissement courant. Requiert la permission de création.</summary>
    /// <param name="requete">Les données de la période de notation à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de la période de notation créée.</returns>
    [HttpPost]
    [RequierPermission("periode_notation.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerPeriodeNotationRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerPeriodeNotationCommand(_utilisateurCourant.EtablissementId!.Value, requete.AnneeScolaireId,
            requete.Nom, requete.DateDebut, requete.DateFin);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Modifie une période de notation existante. Requiert la permission "periode_notation.modifier".</summary>
    /// <param name="id">Identifiant de la période de notation à modifier.</param>
    /// <param name="requete">Les nouvelles données de la période de notation.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPut("{id:guid}")]
    [RequierPermission("periode_notation.modifier")]
    public async Task<IActionResult> Modifier(Guid id, ModifierPeriodeNotationRequeteApi requete, CancellationToken ct)
    {
        var commande = new ModifierPeriodeNotationCommand(_utilisateurCourant.EtablissementId!.Value, id, requete.Nom, requete.DateDebut, requete.DateFin);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Archive (supprime logiquement) une période de notation. Requiert la permission "periode_notation.archiver".</summary>
    /// <param name="id">Identifiant de la période de notation à archiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpDelete("{id:guid}")]
    [RequierPermission("periode_notation.archiver")]
    public async Task<IActionResult> Archiver(Guid id, CancellationToken ct)
    {
        var commande = new ArchiverPeriodeNotationCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer une période de notation.</summary>
/// <param name="AnneeScolaireId">Identifiant de l'année scolaire concernée.</param>
/// <param name="Nom">Nom de la période de notation.</param>
/// <param name="DateDebut">Date de début de la période.</param>
/// <param name="DateFin">Date de fin de la période.</param>
public sealed record CreerPeriodeNotationRequeteApi(Guid AnneeScolaireId, string Nom, DateTime DateDebut, DateTime DateFin);

/// <summary>Corps de la requête pour modifier une période de notation existante.</summary>
/// <param name="Nom">Nom de la période de notation.</param>
/// <param name="DateDebut">Date de début de la période.</param>
/// <param name="DateFin">Date de fin de la période.</param>
public sealed record ModifierPeriodeNotationRequeteApi(string Nom, DateTime DateDebut, DateTime DateFin);
