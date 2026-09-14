using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.JournauxConflit.Commands.ChangerStatutJournalConflit;
using GenieSoft.Application.JournauxConflit.Commands.CreerJournalConflit;
using GenieSoft.Application.JournauxConflit.Queries.ObtenirJournauxConflit;
using GenieSoft.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les journaux de conflits de synchronisation entre appareils de l'établissement.</summary>
[ApiController]
[Route("api/journaux-conflit")]
public sealed class JournauxConflitController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="JournauxConflitController"/>.</summary>
    public JournauxConflitController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les conflits de synchronisation de l'établissement courant, avec filtre optionnel par statut. Requiert la permission "journal_conflit.consulter".</summary>
    /// <param name="statut">Statut pour filtrer les résultats (optionnel).</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des conflits correspondants.</returns>
    [HttpGet]
    [RequierPermission("journal_conflit.consulter")]
    public async Task<ActionResult<IReadOnlyList<JournalConflitDto>>> ObtenirListe([FromQuery] StatutConflit? statut, CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirJournauxConflitQuery(_utilisateurCourant.EtablissementId!.Value, statut), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre un nouveau conflit de synchronisation. Requiert la permission "journal_conflit.creer".</summary>
    /// <param name="requete">Les données du conflit à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du conflit créé.</returns>
    [HttpPost]
    [RequierPermission("journal_conflit.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerJournalConflitRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerJournalConflitCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.NomTable, requete.EnregistrementId,
            requete.AppareilSource1Id, requete.AppareilSource2Id, requete.DonneesConflit);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Change le statut d'un conflit de synchronisation. Requiert la permission "journal_conflit.changer_statut". Retourne 404 si le conflit n'appartient pas à l'établissement courant.</summary>
    /// <param name="id">Identifiant du conflit à modifier.</param>
    /// <param name="requete">Les nouvelles données d'état.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Pas de contenu.</returns>
    [HttpPost("{id:guid}/changer-statut")]
    [RequierPermission("journal_conflit.changer_statut")]
    public async Task<IActionResult> ChangerStatut(Guid id, ChangerStatutJournalConflitRequeteApi requete, CancellationToken ct)
    {
        var commande = new ChangerStatutJournalConflitCommand(
            _utilisateurCourant.EtablissementId!.Value, id, requete.NouveauStatut, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer un journal de conflit.</summary>
/// <param name="NomTable">Nom de la table pour laquelle le conflit s'est produit.</param>
/// <param name="EnregistrementId">Identifiant de l'enregistrement conflictuel.</param>
/// <param name="AppareilSource1Id">Identifiant du premier appareil source impliqué (optionnel).</param>
/// <param name="AppareilSource2Id">Identifiant du deuxième appareil source impliqué (optionnel).</param>
/// <param name="DonneesConflit">Représentation JSON des données conflictuelles (optionnelle).</param>
public sealed record CreerJournalConflitRequeteApi(
    string NomTable, Guid EnregistrementId, Guid? AppareilSource1Id, Guid? AppareilSource2Id, string? DonneesConflit);

/// <summary>Corps de la requête pour changer le statut d'un conflit.</summary>
/// <param name="NouveauStatut">Le nouveau statut du conflit.</param>
public sealed record ChangerStatutJournalConflitRequeteApi(StatutConflit NouveauStatut);
