using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.ElevesTuteurs.Commands.CreerEleveTuteur;
using GenieSoft.Application.ElevesTuteurs.Queries.ObtenirElevesTuteurs;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les relations entre élèves et tuteurs (parents ou responsables légaux).</summary>
[ApiController]
[Route("api/eleves-tuteurs")]
public sealed class ElevesTuteursController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="ElevesTuteursController"/>.</summary>
    public ElevesTuteursController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les relations élève-tuteur de l'établissement courant. Requiert la permission "eleve_tuteur.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des relations élève-tuteur correspondantes.</returns>
    [HttpGet]
    [RequierPermission("eleve_tuteur.consulter")]
    public async Task<ActionResult<IReadOnlyList<EleveTuteurDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirElevesTuteursQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Établit une nouvelle relation entre un élève et un tuteur. Retourne 404 si l'élève ou le tuteur n'existe pas dans l'établissement courant. Requiert la permission "eleve_tuteur.creer".</summary>
    /// <param name="requete">Les données de la relation à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de la relation créée.</returns>
    [HttpPost]
    [RequierPermission("eleve_tuteur.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerEleveTuteurRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerEleveTuteurCommand(_utilisateurCourant.EtablissementId!.Value, requete.EleveId, requete.TuteurId,
            requete.ContactUrgence, requete.OrdrePriorite);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer une relation élève-tuteur.</summary>
/// <param name="EleveId">Identifiant de l'élève concerné.</param>
/// <param name="TuteurId">Identifiant du tuteur concerné.</param>
/// <param name="ContactUrgence">Indique si le tuteur est un contact d'urgence.</param>
/// <param name="OrdrePriorite">Ordre de priorité du tuteur (optionnel).</param>
public sealed record CreerEleveTuteurRequeteApi(Guid EleveId, Guid TuteurId, bool ContactUrgence, int? OrdrePriorite);
