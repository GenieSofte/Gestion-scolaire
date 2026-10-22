using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.SessionsExamen.Commands.AjouterCandidatsDetectes;
using GenieSoft.Application.SessionsExamen.Commands.AjouterClasseSessionExamen;
using GenieSoft.Application.SessionsExamen.Commands.AnnulerConvocationSessionExamen;
using GenieSoft.Application.SessionsExamen.Commands.AnnulerTransmissionSessionExamen;
using GenieSoft.Application.SessionsExamen.Commands.CreerSessionExamen;
using GenieSoft.Application.SessionsExamen.Commands.EnregistrerResultatCandidat;
using GenieSoft.Application.SessionsExamen.Commands.ExporterListeCandidats;
using GenieSoft.Application.SessionsExamen.Commands.MarquerCandidatsConvoques;
using GenieSoft.Application.SessionsExamen.Queries.DetecterNouveauxCandidats;
using GenieSoft.Application.SessionsExamen.Queries.ObtenirCandidatsSession;
using GenieSoft.Application.SessionsExamen.Queries.ObtenirSessionsExamen;
using GenieSoft.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les sessions d'examens nationaux (BEPC, Baccalauréat) et
/// leurs candidats. GénieSchool ne transmet jamais une liste de candidats à un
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

    /// <summary>Annule la transmission d'une liste de candidats, la ramenant à l'étape précédente
    /// (Point 12.1 de l'audit, retour en arrière). Requiert la même permission que la
    /// transmission elle-même.</summary>
    /// <param name="id">Identifiant de la session d'examen.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost("{id:guid}/annuler-transmission")]
    [RequierPermission("session_examen.transmettre")]
    public async Task<IActionResult> AnnulerTransmission(Guid id, CancellationToken ct)
    {
        await _mediateur.Send(new AnnulerTransmissionSessionExamenCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId), ct);
        return NoContent();
    }

    /// <summary>Annule la convocation des candidats, la ramenant à l'étape précédente
    /// (Point 12.1 de l'audit, retour en arrière). Requiert la même permission que la
    /// convocation elle-même.</summary>
    /// <param name="id">Identifiant de la session d'examen.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost("{id:guid}/annuler-convocation")]
    [RequierPermission("session_examen.convoquer")]
    public async Task<IActionResult> AnnulerConvocation(Guid id, CancellationToken ct)
    {
        await _mediateur.Send(new AnnulerConvocationSessionExamenCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId), ct);
        return NoContent();
    }

    /// <summary>Ajoute une classe à une session d'examen déjà créée, tant qu'elle n'a pas encore
    /// été transmise (Point 12.2 de l'audit). Requiert la même permission que la création.</summary>
    /// <param name="id">Identifiant de la session d'examen.</param>
    /// <param name="requete">La classe à ajouter.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost("{id:guid}/classes")]
    [RequierPermission("session_examen.creer")]
    public async Task<ActionResult<int>> AjouterClasse(Guid id, AjouterClasseSessionExamenRequeteApi requete, CancellationToken ct)
    {
        var nombreAjoutes = await _mediateur.Send(
            new AjouterClasseSessionExamenCommand(_utilisateurCourant.EtablissementId!.Value, id, requete.ClasseId, _utilisateurCourant.UtilisateurId), ct);
        return Ok(nombreAjoutes);
    }

    /// <summary>Détecte les élèves inscrits après coup dans une classe déjà représentée dans la
    /// session, pas encore candidats (Point 12.3 de l'audit). Renvoie toujours une liste vide
    /// une fois la session transmise. Requiert la permission de consultation.</summary>
    /// <param name="id">Identifiant de la session d'examen.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpGet("{id:guid}/candidats-detectes")]
    [RequierPermission("session_examen.consulter")]
    public async Task<ActionResult<IReadOnlyList<NouveauCandidatDetecteDto>>> ObtenirCandidatsDetectes(Guid id, CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new DetecterNouveauxCandidatsQuery(_utilisateurCourant.EtablissementId!.Value, id), ct);
        return Ok(resultat);
    }

    /// <summary>Ajoute les candidats détectés par <see cref="ObtenirCandidatsDetectes"/> — re-détecte
    /// au moment de l'appel plutôt que de faire confiance à un instantané potentiellement périmé
    /// (Point 12.3 de l'audit). Requiert la même permission que la création.</summary>
    /// <param name="id">Identifiant de la session d'examen.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost("{id:guid}/candidats-detectes/appliquer")]
    [RequierPermission("session_examen.creer")]
    public async Task<ActionResult<int>> AjouterCandidatsDetectes(Guid id, CancellationToken ct)
    {
        var nombreAjoutes = await _mediateur.Send(new AjouterCandidatsDetectesCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId), ct);
        return Ok(nombreAjoutes);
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

/// <summary>Corps de la requête pour ajouter une classe à une session d'examen existante.</summary>
/// <param name="ClasseId">La classe dont les élèves actifs deviennent candidats.</param>
public sealed record AjouterClasseSessionExamenRequeteApi(Guid ClasseId);
