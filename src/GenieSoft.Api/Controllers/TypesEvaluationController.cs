using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.TypesEvaluation.Commands.ArchiverTypeEvaluation;
using GenieSoft.Application.TypesEvaluation.Commands.CreerTypeEvaluation;
using GenieSoft.Application.TypesEvaluation.Commands.ModifierTypeEvaluation;
using GenieSoft.Application.TypesEvaluation.Queries.ObtenirTypesEvaluation;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les types d'évaluation (contrôle continu, examen, composition, etc.) utilisables dans l'établissement.</summary>
[ApiController]
[Route("api/types-evaluation")]
public sealed class TypesEvaluationController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="TypesEvaluationController"/>.</summary>
    public TypesEvaluationController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste tous les types d'évaluation de l'établissement courant. Nécessite la permission 'type_evaluation.consulter'.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des types d'évaluation.</returns>
    [HttpGet]
    [RequierPermission("type_evaluation.consulter")]
    public async Task<ActionResult<IReadOnlyList<TypeEvaluationDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirTypesEvaluationQuery(_utilisateurCourant.EtablissementId), ct);
        return Ok(resultat);
    }

    /// <summary>Crée un nouveau type d'évaluation. Nécessite la permission 'type_evaluation.creer'.</summary>
    /// <param name="requete">Les données du type d'évaluation à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du type d'évaluation créé.</returns>
    [HttpPost]
    [RequierPermission("type_evaluation.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerTypeEvaluationRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerTypeEvaluationCommand(requete.Code, requete.Libelle, Systeme: false, _utilisateurCourant.EtablissementId, requete.Categorie ?? GenieSoft.Domain.Enums.CategorieEvaluation.Autre);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Modifie un type d'évaluation propre à l'établissement (jamais un type système). Requiert la permission "type_evaluation.modifier".</summary>
    /// <param name="id">Identifiant du type d'évaluation à modifier.</param>
    /// <param name="requete">Les nouvelles données du type d'évaluation.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPut("{id:guid}")]
    [RequierPermission("type_evaluation.modifier")]
    public async Task<IActionResult> Modifier(Guid id, ModifierTypeEvaluationRequeteApi requete, CancellationToken ct)
    {
        var commande = new ModifierTypeEvaluationCommand(_utilisateurCourant.EtablissementId!.Value, id, requete.Code, requete.Libelle, requete.Categorie);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Archive (supprime logiquement) un type d'évaluation propre à l'établissement (jamais un type système). Requiert la permission "type_evaluation.archiver".</summary>
    /// <param name="id">Identifiant du type d'évaluation à archiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpDelete("{id:guid}")]
    [RequierPermission("type_evaluation.archiver")]
    public async Task<IActionResult> Archiver(Guid id, CancellationToken ct)
    {
        var commande = new ArchiverTypeEvaluationCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer un type d'évaluation.</summary>
/// <param name="Code">Code unique du type d'évaluation (ex. "CC", "EXA", "COMP").</param>
/// <param name="Libelle">Libellé descriptif du type d'évaluation (ex. "Contrôle continu", "Examen", "Composition").</param>
/// <param name="Categorie">Catégorie de l'évaluation (optionnel).</param>
public sealed record CreerTypeEvaluationRequeteApi(string Code, string Libelle, GenieSoft.Domain.Enums.CategorieEvaluation? Categorie = null);

/// <summary>Corps de la requête pour modifier un type d'évaluation existant.</summary>
/// <param name="Code">Code du type d'évaluation.</param>
/// <param name="Libelle">Libellé du type d'évaluation.</param>
/// <param name="Categorie">Catégorie de l'évaluation (optionnel).</param>
public sealed record ModifierTypeEvaluationRequeteApi(string Code, string Libelle, GenieSoft.Domain.Enums.CategorieEvaluation? Categorie = null);
