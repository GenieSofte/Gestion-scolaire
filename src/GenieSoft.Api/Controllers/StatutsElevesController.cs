using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.StatutsEleves.Commands.CreerStatutEleve;
using GenieSoft.Application.StatutsEleves.Queries.ObtenirStatutsEleves;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les statuts des élèves dans l'établissement (actif, transféré, retiré, etc.).</summary>
[ApiController]
[Route("api/statuts-eleves")]
public sealed class StatutsElevesController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="StatutsElevesController"/>.</summary>
    public StatutsElevesController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les statuts d'élève de l'établissement. Requiert la permission de consultation.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des statuts d'élève correspondants.</returns>
    [HttpGet]
    [RequierPermission("statut_eleve.consulter")]
    public async Task<ActionResult<IReadOnlyList<StatutEleveDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirStatutsElevesQuery(_utilisateurCourant.EtablissementId), ct);
        return Ok(resultat);
    }

    /// <summary>Crée un nouveau statut d'élève dans l'établissement. Requiert la permission de création.</summary>
    /// <param name="requete">Les données du statut d'élève à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du statut d'élève créé.</returns>
    [HttpPost]
    [RequierPermission("statut_eleve.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerStatutEleveRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerStatutEleveCommand(requete.Code, requete.Libelle, Systeme: false, _utilisateurCourant.EtablissementId, requete.CompteCommeActif);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer un statut d'élève.</summary>
/// <param name="Code">Code unique identifiant le statut d'élève (un index unique
/// (EtablissementId, Code) rejette les doublons avec une 409).</param>
/// <param name="Libelle">Libellé lisible du statut d'élève.</param>
/// <param name="CompteCommeActif">Vrai (par défaut) si un élève portant ce statut
/// doit compter comme actif — faux pour un statut de sortie ("Transféré",
/// "Diplômé", "Abandonné"...).</param>
public sealed record CreerStatutEleveRequeteApi(string Code, string Libelle, bool CompteCommeActif = true);
