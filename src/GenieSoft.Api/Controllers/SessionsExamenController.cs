using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.SessionsExamen.Commands.CreerSessionExamen;
using GenieSoft.Application.SessionsExamen.Commands.EnregistrerResultatCandidat;
using GenieSoft.Application.SessionsExamen.Commands.ExporterListeCandidats;
using GenieSoft.Application.SessionsExamen.Commands.MarquerCandidatsConvoques;
using GenieSoft.Application.SessionsExamen.Queries.ObtenirCandidatsSession;
using GenieSoft.Application.SessionsExamen.Queries.ObtenirSessionsExamen;
using GenieSoft.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les sessions d'examens nationaux (BEPC, Baccalauréat) et
/// leurs candidats. GénieSoft ne transmet jamais une liste de candidats à un
/// tiers (direction régionale, OBEECS) : il suit seulement l'état de cette
/// transmission, qui reste un processus humain hors application (UC-023).</summary>
[ApiController]
[Route("api/sessions-examen")]
public sealed class SessionsExamenController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="SessionsExamenController"/>.</summary>
    public SessionsExamenController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les sessions d'examens de l'établissement courant. Requiert la permission de consultation.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpGet]
    [RequierPermission("session_examen.consulter")]
    public async Task<ActionResult<IReadOnlyList<SessionExamenDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirSessionsExamenQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Liste les candidats d'une session d'examen. Requiert la permission de consultation.</summary>
    /// <param name="id">Identifiant de la session d'examen.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpGet("{id:guid}/candidats")]
    [RequierPermission("session_examen.consulter")]
    public async Task<ActionResult<IReadOnlyList<CandidatExamenDto>>> ObtenirCandidats(Guid id, CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirCandidatsSessionQuery(_utilisateurCourant.EtablissementId!.Value, id), ct);
        return Ok(resultat);
    }

    /// <summary>Crée une session d'examen et constitue sa liste de candidats à partir des classes choisies (tout élève actif qui y est inscrit). Requiert la permission de création.</summary>
    /// <param name="requete">Le type d'examen, l'année scolaire et les classes source des candidats.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost]
    [RequierPermission("session_examen.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerSessionExamenRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerSessionExamenCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.Type, requete.AnneeScolaireId, requete.ClasseIds, _utilisateurCourant.UtilisateurId);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Marque la liste des candidats comme transmise (étape suivante du stepper). Requiert la permission de transmission.</summary>
    /// <param name="id">Identifiant de la session d'examen.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost("{id:guid}/exporter")]
    [RequierPermission("session_examen.transmettre")]
    public async Task<IActionResult> Exporter(Guid id, CancellationToken ct)
    {
        await _mediateur.Send(new ExporterListeCandidatsCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId), ct);
        return NoContent();
    }

    /// <summary>Marque les candidats de la session comme convoqués. Requiert la permission de convocation.</summary>
    /// <param name="id">Identifiant de la session d'examen.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost("{id:guid}/convoquer")]
    [RequierPermission("session_examen.convoquer")]
    public async Task<IActionResult> Convoquer(Guid id, CancellationToken ct)
    {
        await _mediateur.Send(new MarquerCandidatsConvoquesCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId), ct);
        return NoContent();
    }

    /// <summary>Enregistre le résultat d'un candidat (Admis/Ajourné). Requiert la permission d'enregistrement de résultat.</summary>
    /// <param name="id">Identifiant de la session d'examen.</param>
    /// <param name="candidatId">Identifiant du candidat.</param>
    /// <param name="requete">Le résultat du candidat.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost("{id:guid}/candidats/{candidatId:guid}/resultat")]
    [RequierPermission("candidat_examen.enregistrer_resultat")]
    public async Task<IActionResult> EnregistrerResultat(Guid id, Guid candidatId, EnregistrerResultatCandidatRequeteApi requete, CancellationToken ct)
    {
        var commande = new EnregistrerResultatCandidatCommand(_utilisateurCourant.EtablissementId!.Value, id, candidatId, requete.Resultat, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer une session d'examen.</summary>
/// <param name="Type">Type d'examen (BEPC, Baccalauréat).</param>
/// <param name="AnneeScolaireId">Année scolaire de la session.</param>
/// <param name="ClasseIds">Classes dont les élèves actifs deviennent candidats.</param>
public sealed record CreerSessionExamenRequeteApi(TypeExamen Type, Guid AnneeScolaireId, IReadOnlyList<Guid> ClasseIds);

/// <summary>Corps de la requête pour enregistrer le résultat d'un candidat.</summary>
/// <param name="Resultat">Le résultat du candidat (Admis, Ajourné).</param>
public sealed record EnregistrerResultatCandidatRequeteApi(ResultatExamen Resultat);
