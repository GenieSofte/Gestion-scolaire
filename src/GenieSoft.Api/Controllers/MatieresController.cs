using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Matieres.Commands.ArchiverMatiere;
using GenieSoft.Application.Matieres.Commands.CreerMatiere;
using GenieSoft.Application.Matieres.Commands.ModifierMatiere;
using GenieSoft.Application.Matieres.Commands.ReactiverMatiere;
using GenieSoft.Application.Matieres.Queries.ObtenirMatieres;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les matières (disciplines) enseignées dans l'établissement.</summary>
[ApiController]
[Route("api/matieres")]
public sealed class MatieresController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="MatieresController"/>.</summary>
    public MatieresController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les matières de l'établissement courant. Requiert la permission "matiere.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des matières correspondantes.</returns>
    [HttpGet]
    [RequierPermission("matiere.consulter")]
    public async Task<ActionResult<IReadOnlyList<MatiereDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirMatieresQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre une nouvelle matière. Requiert la permission "matiere.creer".</summary>
    /// <param name="requete">Les données de la matière à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de la matière créée.</returns>
    [HttpPost]
    [RequierPermission("matiere.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerMatiereRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerMatiereCommand(_utilisateurCourant.EtablissementId!.Value, requete.Nom, requete.Code);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Modifie l'identité (nom, code) d'une matière existante. Requiert la permission "matiere.modifier".</summary>
    /// <param name="id">Identifiant de la matière à modifier.</param>
    /// <param name="requete">Les nouvelles données de la matière.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPut("{id:guid}")]
    [RequierPermission("matiere.modifier")]
    public async Task<IActionResult> Modifier(Guid id, ModifierMatiereRequeteApi requete, CancellationToken ct)
    {
        var commande = new ModifierMatiereCommand(_utilisateurCourant.EtablissementId!.Value, id, requete.Nom, requete.Code,
            requete.OrdreBulletin is { } ordre ? new PresentationMatiereBulletin(ordre, requete.GroupeBulletin, requete.Nature ?? GenieSoft.Domain.Enums.NatureMatiere.Normale) : null);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Archive (supprime logiquement) une matière. Requiert la permission "matiere.archiver".</summary>
    /// <param name="id">Identifiant de la matière à archiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpDelete("{id:guid}")]
    [RequierPermission("matiere.archiver")]
    public async Task<IActionResult> Archiver(Guid id, CancellationToken ct)
    {
        var commande = new ArchiverMatiereCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Annule l'archivage d'une matière. Même permission que l'archivage
    /// ("matiere.archiver" — aucun rôle ne détient de permission "matiere.reactiver"
    /// séparée, même convention que Classe/NiveauClasse).</summary>
    /// <param name="id">Identifiant de la matière à réactiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost("{id:guid}/reactiver")]
    [RequierPermission("matiere.archiver")]
    public async Task<IActionResult> Reactiver(Guid id, CancellationToken ct)
    {
        var commande = new ReactiverMatiereCommand(_utilisateurCourant.EtablissementId!.Value, id);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer une nouvelle matière.</summary>
/// <param name="Nom">Nom de la matière.</param>
/// <param name="Code">Code optionnel d'identification de la matière (ex. "FR", "MATH", "SCI").</param>
public sealed record CreerMatiereRequeteApi(string Nom, string? Code);

/// <summary>Corps de la requête pour modifier une matière existante.</summary>
/// <param name="Nom">Nom de la matière.</param>
/// <param name="Code">Code optionnel d'identification de la matière.</param>
/// <param name="OrdreBulletin">Position de la matière sur le bulletin (optionnel).</param>
/// <param name="GroupeBulletin">Groupe de la matière sur le bulletin (optionnel).</param>
/// <param name="Nature">Nature de la matière (optionnel).</param>
public sealed record ModifierMatiereRequeteApi(
    string Nom, string? Code, int? OrdreBulletin = null, string? GroupeBulletin = null, GenieSoft.Domain.Enums.NatureMatiere? Nature = null);
