using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.StatutsEnseignants.Commands.CreerStatutEnseignant;
using GenieSoft.Application.StatutsEnseignants.Queries.ObtenirStatutsEnseignants;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les statuts des enseignants dans l'établissement (titulaire, contractuel, stagiaire, etc.).</summary>
[ApiController]
[Route("api/statuts-enseignants")]
public sealed class StatutsEnseignantsController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="StatutsEnseignantsController"/>.</summary>
    public StatutsEnseignantsController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les statuts d'enseignant de l'établissement. Requiert la permission de consultation.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des statuts d'enseignant correspondants.</returns>
    [HttpGet]
    [RequierPermission("statut_enseignant.consulter")]
    public async Task<ActionResult<IReadOnlyList<StatutEnseignantDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirStatutsEnseignantsQuery(_utilisateurCourant.EtablissementId), ct);
        return Ok(resultat);
    }

    /// <summary>Crée un nouveau statut d'enseignant dans l'établissement. Requiert la permission de création.</summary>
    /// <param name="requete">Les données du statut d'enseignant à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du statut d'enseignant créé.</returns>
    [HttpPost]
    [RequierPermission("statut_enseignant.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerStatutEnseignantRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerStatutEnseignantCommand(requete.Code, requete.Libelle, Systeme: false, _utilisateurCourant.EtablissementId);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer un statut d'enseignant.</summary>
/// <param name="Code">Code unique identifiant le statut d'enseignant.</param>
/// <param name="Libelle">Libellé lisible du statut d'enseignant.</param>
public sealed record CreerStatutEnseignantRequeteApi(string Code, string Libelle);
