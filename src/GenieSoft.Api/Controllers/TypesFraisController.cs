using GenieSoft.Domain.Regles;
using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.TypesFrais.Commands.ArchiverTypeFrais;
using GenieSoft.Application.TypesFrais.Commands.CreerTypeFrais;
using GenieSoft.Application.TypesFrais.Queries.ObtenirTypesFrais;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les types de frais (scolarité, cantine, transport, etc.) facturables aux tuteurs.</summary>
[ApiController]
[Route("api/types-frais")]
public sealed class TypesFraisController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="TypesFraisController"/>.</summary>
    public TypesFraisController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste tous les types de frais de l'établissement courant. Nécessite la permission 'type_frais.consulter'.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des types de frais.</returns>
    [HttpGet]
    [RequierPermission("type_frais.consulter")]
    public async Task<ActionResult<IReadOnlyList<TypeFraisDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirTypesFraisQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Crée un nouveau type de frais. Nécessite la permission 'type_frais.creer'.</summary>
    /// <param name="requete">Les données du type de frais à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du type de frais créé.</returns>
    [HttpPost]
    [RequierPermission("type_frais.creer")]
    [RequierPermission(DroitsFrais.Parametrer)] // Finances, Travail 2 : en plus du droit de la route
    public async Task<ActionResult<Guid>> Creer(CreerTypeFraisRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerTypeFraisCommand(
            requete.Nom, requete.Code, requete.Obligatoire, requete.Recurrent, requete.MontantDefaut, Systeme: false, _utilisateurCourant.EtablissementId!.Value);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Archive (supprime logiquement) un type de frais personnalisé de l'établissement
    /// courant. Un type système ne peut pas être archivé. Requiert la permission "type_frais.archiver".</summary>
    /// <param name="id">Identifiant du type de frais à archiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpDelete("{id:guid}")]
    [RequierPermission("type_frais.archiver")]
    [RequierPermission(DroitsFrais.Parametrer)] // Finances, Travail 2 : en plus du droit de la route
    public async Task<IActionResult> Archiver(Guid id, CancellationToken ct)
    {
        var commande = new ArchiverTypeFraisCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer un type de frais.</summary>
/// <param name="Nom">Nom du type de frais (ex. "Scolarité", "Cantine", "Transport").</param>
/// <param name="Code">Code unique du type de frais (ex. "SCOL", "CANT", "TRANSP"), optionnel.</param>
/// <param name="Obligatoire">Indique si ce type de frais est obligatoire pour tous les élèves.</param>
/// <param name="Recurrent">Indique si ce type de frais est facturé périodiquement.</param>
/// <param name="MontantDefaut">Montant par défaut suggéré pour ce type de frais, optionnel.</param>
public sealed record CreerTypeFraisRequeteApi(string Nom, string? Code, bool Obligatoire, bool Recurrent, decimal? MontantDefaut);
