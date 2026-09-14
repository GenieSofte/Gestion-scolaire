using GenieSoft.Api.Authorization;
using GenieSoft.Application.AutorisationsSortie.Commands.ChangerStatutAutorisationSortie;
using GenieSoft.Application.AutorisationsSortie.Commands.CreerAutorisationSortie;
using GenieSoft.Application.AutorisationsSortie.Queries.ObtenirAutorisationsSortie;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les autorisations de sortie des élèves durant les heures scolaires.</summary>
[ApiController]
[Route("api/autorisations-sortie")]
public sealed class AutorisationsSortieController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="AutorisationsSortieController"/>.</summary>
    public AutorisationsSortieController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les autorisations de sortie de l'établissement courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des autorisations de sortie.</returns>
    [HttpGet]
    [RequierPermission("autorisation_sortie.consulter")]
    public async Task<ActionResult<IReadOnlyList<AutorisationSortieDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirAutorisationsSortieQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre une nouvelle autorisation de sortie pour un élève.</summary>
    /// <param name="requete">Les données de l'autorisation à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'autorisation créée.</returns>
    [HttpPost]
    [RequierPermission("autorisation_sortie.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerAutorisationSortieRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerAutorisationSortieCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.EleveId, requete.Date, requete.NomPersonneAutorisee,
            requete.HeureDebut, requete.HeureFin, requete.Motif, requete.TelephonePersonneAutorisee,
            requete.ConsentementParentPapier, _utilisateurCourant.UtilisateurId!.Value);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Change le statut d'une autorisation de sortie existante (approuvée, rejetée, expirée). Retourne 404 si l'autorisation n'existe pas dans l'établissement courant.</summary>
    /// <param name="id">Identifiant de l'autorisation de sortie.</param>
    /// <param name="requete">Les données du changement de statut.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Pas de contenu en cas de succès.</returns>
    [HttpPost("{id:guid}/changer-statut")]
    [RequierPermission("autorisation_sortie.changer_statut")]
    public async Task<IActionResult> ChangerStatut(Guid id, ChangerStatutAutorisationSortieRequeteApi requete, CancellationToken ct)
    {
        var commande = new ChangerStatutAutorisationSortieCommand(_utilisateurCourant.EtablissementId!.Value, id, requete.NouveauStatut);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer une autorisation de sortie.</summary>
/// <param name="EleveId">Identifiant de l'élève autorisé à sortir.</param>
/// <param name="Date">Date de l'autorisation de sortie.</param>
/// <param name="NomPersonneAutorisee">Nom de la personne autorisée à récupérer l'élève.</param>
/// <param name="HeureDebut">Heure de début de la sortie (optionnelle).</param>
/// <param name="HeureFin">Heure de fin de la sortie (optionnelle).</param>
/// <param name="Motif">Motif de la sortie (optionnel).</param>
/// <param name="TelephonePersonneAutorisee">Numéro de téléphone de la personne autorisée (optionnel).</param>
/// <param name="ConsentementParentPapier">Indique si le consentement parental papier a été obtenu.</param>
public sealed record CreerAutorisationSortieRequeteApi(
    Guid EleveId, DateTime Date, string NomPersonneAutorisee, TimeSpan? HeureDebut, TimeSpan? HeureFin,
    string? Motif, string? TelephonePersonneAutorisee, bool ConsentementParentPapier);

/// <summary>Corps de la requête pour changer le statut d'une autorisation de sortie.</summary>
/// <param name="NouveauStatut">Le nouveau statut de l'autorisation de sortie.</param>
public sealed record ChangerStatutAutorisationSortieRequeteApi(StatutAutorisationSortie NouveauStatut);
