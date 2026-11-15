using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.CreneauxEdt.Commands.ArchiverCreneau;
using GenieSoft.Application.CreneauxEdt.Commands.CreerCreneau;
using GenieSoft.Application.CreneauxEdt.Commands.ModifierCreneau;
using GenieSoft.Application.CreneauxEdt.Queries.ObtenirCreneaux;
using GenieSoft.Application.CreneauxEdt.Queries.ObtenirPeriodes;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les créneaux de l'emploi du temps pour les classes, matières et enseignants.</summary>
[ApiController]
[Route("api/creneaux-edt")]
public sealed class CreneauxEdtController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="CreneauxEdtController"/>.</summary>
    public CreneauxEdtController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les créneaux de l'emploi du temps avec filtres optionnels par classe, enseignant ou année scolaire. Requiert la permission "creneau_edt.consulter".</summary>
    /// <param name="classeId">Identifiant de la classe pour filtrer (optionnel).</param>
    /// <param name="enseignantId">Identifiant de l'enseignant pour filtrer (optionnel).</param>
    /// <param name="anneeScolaireId">Identifiant de l'année scolaire pour filtrer (optionnel).</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des créneaux correspondant aux critères.</returns>
    [HttpGet]
    [RequierPermission("creneau_edt.consulter")]
    public async Task<ActionResult<IReadOnlyList<CreneauEdtDto>>> ObtenirListe(
        [FromQuery] Guid? classeId, [FromQuery] Guid? enseignantId, [FromQuery] Guid? anneeScolaireId, CancellationToken ct)
    {
        var resultat = await _mediateur.Send(
            new ObtenirCreneauxQuery(_utilisateurCourant.EtablissementId!.Value, classeId, enseignantId, anneeScolaireId), ct);
        return Ok(resultat);
    }

    /// <summary>Liste les périodes de validité (non archivées) de l'emploi du temps d'une classe, par date de début. Requiert la permission "creneau_edt.consulter".</summary>
    /// <param name="classeId">Identifiant de la classe.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Les périodes de la classe.</returns>
    [HttpGet("periodes")]
    [RequierPermission("creneau_edt.consulter")]
    public async Task<ActionResult<IReadOnlyList<PeriodeEdtDto>>> ObtenirPeriodes([FromQuery] Guid classeId, CancellationToken ct) =>
        Ok(await _mediateur.Send(new ObtenirPeriodesEdtQuery(_utilisateurCourant.EtablissementId!.Value, classeId), ct));

    /// <summary>Crée un nouveau créneau dans l'emploi du temps. Requiert la permission "creneau_edt.creer".</summary>
    /// <param name="requete">Les données du créneau à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du créneau créé.</returns>
    [HttpPost]
    [RequierPermission("creneau_edt.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerCreneauRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerCreneauCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.ClasseId, requete.MatiereId, requete.EnseignantId, requete.AnneeScolaireId,
            requete.JourSemaine, requete.HeureDebut, requete.HeureFin, requete.Salle, _utilisateurCourant.UtilisateurId);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Modifie un créneau existant. Retourne 404 si le créneau n'existe pas dans l'établissement courant. Requiert la permission "creneau_edt.modifier".</summary>
    /// <param name="id">Identifiant du créneau à modifier.</param>
    /// <param name="requete">Les données mises à jour du créneau.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Pas de contenu en cas de succès.</returns>
    [HttpPut("{id:guid}")]
    [RequierPermission("creneau_edt.modifier")]
    public async Task<IActionResult> Modifier(Guid id, ModifierCreneauRequeteApi requete, CancellationToken ct)
    {
        var commande = new ModifierCreneauCommand(
            _utilisateurCourant.EtablissementId!.Value, id, requete.MatiereId, requete.EnseignantId,
            requete.JourSemaine, requete.HeureDebut, requete.HeureFin, requete.Salle, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Archive (supprime logiquement) un créneau. Retourne 404 si le créneau n'existe pas dans l'établissement courant. Requiert la permission "creneau_edt.archiver".</summary>
    /// <param name="id">Identifiant du créneau à archiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Pas de contenu en cas de succès.</returns>
    [HttpDelete("{id:guid}")]
    [RequierPermission("creneau_edt.archiver")]
    public async Task<IActionResult> Archiver(Guid id, CancellationToken ct)
    {
        var commande = new ArchiverCreneauCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer un créneau.</summary>
/// <param name="ClasseId">Identifiant de la classe concernée.</param>
/// <param name="MatiereId">Identifiant de la matière enseignée.</param>
/// <param name="EnseignantId">Identifiant de l'enseignant responsable.</param>
/// <param name="AnneeScolaireId">Identifiant de l'année scolaire.</param>
/// <param name="JourSemaine">Jour de la semaine (1=lundi, 7=dimanche).</param>
/// <param name="HeureDebut">Heure de début du créneau.</param>
/// <param name="HeureFin">Heure de fin du créneau.</param>
/// <param name="Salle">Identifiant ou nom de la salle (optionnel).</param>
public sealed record CreerCreneauRequeteApi(
    Guid ClasseId, Guid MatiereId, Guid EnseignantId, Guid AnneeScolaireId, int JourSemaine, TimeSpan HeureDebut, TimeSpan HeureFin, string? Salle);

/// <summary>Corps de la requête pour modifier un créneau.</summary>
/// <param name="MatiereId">Identifiant de la matière enseignée.</param>
/// <param name="EnseignantId">Identifiant de l'enseignant responsable.</param>
/// <param name="JourSemaine">Jour de la semaine (1=lundi, 7=dimanche).</param>
/// <param name="HeureDebut">Heure de début du créneau.</param>
/// <param name="HeureFin">Heure de fin du créneau.</param>
/// <param name="Salle">Identifiant ou nom de la salle (optionnel).</param>
public sealed record ModifierCreneauRequeteApi(Guid MatiereId, Guid EnseignantId, int JourSemaine, TimeSpan HeureDebut, TimeSpan HeureFin, string? Salle);
