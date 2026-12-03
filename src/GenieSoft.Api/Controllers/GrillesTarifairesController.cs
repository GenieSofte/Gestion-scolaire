using GenieSoft.Domain.Regles;
using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.GrillesTarifaires.Commands.ArchiverGrilleTarifaire;
using GenieSoft.Application.GrillesTarifaires.Commands.CreerGrilleTarifaire;
using GenieSoft.Application.GrillesTarifaires.Commands.ModifierGrilleTarifaire;
using GenieSoft.Application.GrillesTarifaires.Queries.ObtenirGrillesTarifaires;
using GenieSoft.Application.GrillesTarifaires.Queries.ResoudreMontantGrilleTarifaire;
using GenieSoft.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère la grille tarifaire de l'établissement (montants par défaut selon secteur et type d'enseignement).</summary>
[ApiController]
[Route("api/grilles-tarifaires")]
public sealed class GrillesTarifairesController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="GrillesTarifairesController"/>.</summary>
    public GrillesTarifairesController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les grilles tarifaires de l'établissement courant. Requiert la permission "grille_tarifaire.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des grilles tarifaires.</returns>
    [HttpGet]
    [RequierPermission("grille_tarifaire.consulter")]
    public async Task<ActionResult<IReadOnlyList<GrilleTarifaireDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirGrillesTarifairesQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre une nouvelle grille tarifaire pour l'établissement courant. Requiert la permission "grille_tarifaire.creer".</summary>
    /// <param name="requete">Les données de la grille tarifaire à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de la grille tarifaire créée.</returns>
    [HttpPost]
    [RequierPermission("grille_tarifaire.creer")]
    [RequierPermission(DroitsFrais.Parametrer)] // Finances, Travail 2 : en plus du droit de la route
    public async Task<ActionResult<Guid>> Creer(CreerGrilleTarifaireRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerGrilleTarifaireCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.TypeFraisId, requete.PeriodeFraisId, requete.Secteur, requete.TypeEnseignement,
            requete.Montant, requete.NiveauClasseId);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Résout le montant suggéré pour un type de frais/une période donnés et la classe
    /// d'un élève (priorité à la grille du niveau de cette classe, repli sur la grille
    /// générique du secteur × type d'enseignement) — RAPPORT.md §74. Requiert la permission
    /// "grille_tarifaire.consulter" (lecture seule).</summary>
    /// <param name="typeFraisId">Le type de frais à assigner.</param>
    /// <param name="periodeFraisId">La période de frais concernée.</param>
    /// <param name="classeId">La classe actuelle de l'élève.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Le montant suggéré, ou <see langword="null"/> si aucune grille ne s'applique.</returns>
    [HttpGet("resoudre")]
    [RequierPermission("grille_tarifaire.consulter")]
    public async Task<ActionResult<decimal?>> Resoudre([FromQuery] Guid typeFraisId, [FromQuery] Guid periodeFraisId, [FromQuery] Guid classeId, CancellationToken ct)
    {
        var resultat = await _mediateur.Send(
            new ResoudreMontantGrilleTarifaireQuery(_utilisateurCourant.EtablissementId!.Value, typeFraisId, periodeFraisId, classeId), ct);
        return Ok(resultat);
    }

    /// <summary>Modifie le montant d'une grille tarifaire existante. La combinaison secteur ×
    /// type d'enseignement × type de frais × période n'est pas modifiable (elle définit
    /// l'identité de la grille). Requiert la permission "grille_tarifaire.modifier".</summary>
    /// <param name="id">Identifiant de la grille tarifaire à modifier.</param>
    /// <param name="requete">Le nouveau montant.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPut("{id:guid}")]
    [RequierPermission("grille_tarifaire.modifier")]
    [RequierPermission(DroitsFrais.Parametrer)] // Finances, Travail 2 : en plus du droit de la route
    public async Task<IActionResult> Modifier(Guid id, ModifierGrilleTarifaireRequeteApi requete, CancellationToken ct)
    {
        var commande = new ModifierGrilleTarifaireCommand(_utilisateurCourant.EtablissementId!.Value, id, requete.Montant);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Archive (supprime logiquement) une grille tarifaire. Requiert la permission "grille_tarifaire.archiver".</summary>
    /// <param name="id">Identifiant de la grille tarifaire à archiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpDelete("{id:guid}")]
    [RequierPermission("grille_tarifaire.archiver")]
    [RequierPermission(DroitsFrais.Parametrer)] // Finances, Travail 2 : en plus du droit de la route
    public async Task<IActionResult> Archiver(Guid id, CancellationToken ct)
    {
        var commande = new ArchiverGrilleTarifaireCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer une grille tarifaire. NiveauClasseId (optionnel,
/// RAPPORT.md §74) : null pour un tarif générique du secteur × type d'enseignement, ou
/// l'identifiant d'un niveau pour un tarif spécifique à ce niveau (ex. Terminale ≠ 6ème).</summary>
public sealed record CreerGrilleTarifaireRequeteApi(
    Guid TypeFraisId, Guid PeriodeFraisId, Secteur Secteur, TypeEnseignement TypeEnseignement, decimal Montant, Guid? NiveauClasseId = null);

/// <summary>Corps de la requête pour modifier le montant d'une grille tarifaire existante.</summary>
public sealed record ModifierGrilleTarifaireRequeteApi(decimal Montant);
