using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.JournauxSynchronisation.Commands.CommencerSynchronisation;
using GenieSoft.Application.JournauxSynchronisation.Commands.EchouerSynchronisation;
using GenieSoft.Application.JournauxSynchronisation.Commands.TerminerSynchronisation;
using GenieSoft.Application.JournauxSynchronisation.Queries.ObtenirJournauxSynchronisation;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les journaux de synchronisation des données entre appareils de l'établissement.</summary>
[ApiController]
[Route("api/journaux-synchronisation")]
public sealed class JournauxSynchronisationController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="JournauxSynchronisationController"/>.</summary>
    public JournauxSynchronisationController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les journaux de synchronisation de l'établissement courant, avec filtre optionnel par appareil. Requiert la permission "journal_synchronisation.consulter".</summary>
    /// <param name="appareilId">Identifiant de l'appareil pour filtrer les résultats (optionnel).</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des journaux de synchronisation correspondants.</returns>
    [HttpGet]
    [RequierPermission("journal_synchronisation.consulter")]
    public async Task<ActionResult<IReadOnlyList<JournalSynchronisationDto>>> ObtenirListe([FromQuery] Guid? appareilId, CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirJournauxSynchronisationQuery(_utilisateurCourant.EtablissementId!.Value, appareilId), ct);
        return Ok(resultat);
    }

    /// <summary>Lance une nouvelle synchronisation pour un appareil donné. Requiert la permission "journal_synchronisation.commencer".</summary>
    /// <param name="requete">Les données de synchronisation à commencer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du journal de synchronisation créé.</returns>
    [HttpPost("commencer")]
    [RequierPermission("journal_synchronisation.commencer")]
    public async Task<ActionResult<Guid>> Commencer(CommencerSynchronisationRequeteApi requete, CancellationToken ct)
    {
        var commande = new CommencerSynchronisationCommand(_utilisateurCourant.EtablissementId!.Value, requete.AppareilId);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Termine une synchronisation en cours. Requiert la permission "journal_synchronisation.terminer". Retourne 404 si le journal n'appartient pas à l'établissement courant.</summary>
    /// <param name="id">Identifiant du journal de synchronisation à terminer.</param>
    /// <param name="requete">Les données de fin de synchronisation.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Pas de contenu.</returns>
    [HttpPost("{id:guid}/terminer")]
    [RequierPermission("journal_synchronisation.terminer")]
    public async Task<IActionResult> Terminer(Guid id, TerminerSynchronisationRequeteApi requete, CancellationToken ct)
    {
        var commande = new TerminerSynchronisationCommand(
            _utilisateurCourant.EtablissementId!.Value, id, requete.EnregistrementsPousses, requete.EnregistrementsTires);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Marque une synchronisation comme échouée. Requiert la permission "journal_synchronisation.terminer". Retourne 404 si le journal n'appartient pas à l'établissement courant.</summary>
    /// <param name="id">Identifiant du journal de synchronisation à marquer comme échoué.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Pas de contenu.</returns>
    [HttpPost("{id:guid}/echouer")]
    [RequierPermission("journal_synchronisation.terminer")]
    public async Task<IActionResult> Echouer(Guid id, CancellationToken ct)
    {
        var commande = new EchouerSynchronisationCommand(_utilisateurCourant.EtablissementId!.Value, id);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour commencer une nouvelle synchronisation.</summary>
/// <param name="AppareilId">Identifiant de l'appareil qui initie la synchronisation.</param>
public sealed record CommencerSynchronisationRequeteApi(Guid AppareilId);

/// <summary>Corps de la requête pour terminer une synchronisation.</summary>
/// <param name="EnregistrementsPousses">Nombre d'enregistrements envoyés vers le serveur.</param>
/// <param name="EnregistrementsTires">Nombre d'enregistrements reçus depuis le serveur.</param>
public sealed record TerminerSynchronisationRequeteApi(int EnregistrementsPousses, int EnregistrementsTires);
