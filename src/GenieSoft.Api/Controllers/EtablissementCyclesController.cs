using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.EtablissementCycles.Commands.ActiverCycle;
using GenieSoft.Application.EtablissementCycles.Queries.ObtenirCyclesActifs;
using GenieSoft.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère l'activation des cycles pédagogiques pour l'établissement.</summary>
[ApiController]
[Route("api/etablissement-cycles")]
public sealed class EtablissementCyclesController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="EtablissementCyclesController"/>.</summary>
    public EtablissementCyclesController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les cycles actifs de l'établissement courant. Requiert la permission "etablissement_cycle.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des cycles actifs.</returns>
    [HttpGet]
    [RequierPermission("etablissement_cycle.consulter")]
    public async Task<ActionResult<IReadOnlyList<CycleActifDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirCyclesActifsQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Active un cycle pédagogique pour l'établissement courant. Requiert la permission "etablissement_cycle.creer".</summary>
    /// <param name="requete">Les données du cycle à activer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du cycle activé.</returns>
    [HttpPost]
    [RequierPermission("etablissement_cycle.creer")]
    public async Task<ActionResult<Guid>> Activer(ActiverCycleRequeteApi requete, CancellationToken ct)
    {
        var commande = new ActiverCycleCommand(_utilisateurCourant.EtablissementId!.Value, requete.Cycle);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour activer un cycle.</summary>
/// <param name="Cycle">Le cycle pédagogique à activer.</param>
public sealed record ActiverCycleRequeteApi(Cycle Cycle);
