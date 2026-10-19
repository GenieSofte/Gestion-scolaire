using GenieSoft.Api.Authorization;
using GenieSoft.Application.AffectationsEnseignants.Commands.ArchiverAffectationEnseignant;
using GenieSoft.Application.AffectationsEnseignants.Commands.CreerAffectationEnseignant;
using GenieSoft.Application.AffectationsEnseignants.Queries.ObtenirAffectationsEnseignants;
using GenieSoft.Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les affectations des enseignants aux classes et matières.</summary>
[ApiController]
[Route("api/affectations-enseignants")]
public sealed class AffectationsEnseignantsController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="AffectationsEnseignantsController"/>.</summary>
    public AffectationsEnseignantsController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les affectations des enseignants de l'établissement courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des affectations d'enseignants.</returns>
    [HttpGet]
    [RequierPermission("affectation_enseignant.consulter")]
    public async Task<ActionResult<IReadOnlyList<AffectationEnseignantDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirAffectationsEnseignantsQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Crée une nouvelle affectation d'enseignant à une classe et matière.</summary>
    /// <param name="requete">Les données de l'affectation à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'affectation créée.</returns>
    [HttpPost]
    [RequierPermission("affectation_enseignant.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerAffectationEnseignantRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerAffectationEnseignantCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.EnseignantId, requete.ClasseId, requete.MatiereId, requete.AnneeScolaireId,
            requete.Coefficient, requete.HeuresParSemaine, requete.ProfesseurPrincipal);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Archive (supprime logiquement) une affectation d'enseignant — utilisé
    /// par le Client pour désactiver l'ancien titulaire d'une classe avant d'en créer
    /// un nouveau (Point 7.3 de l'audit). Même permission que la création : seul
    /// quelqu'un qui peut créer une affectation peut retirer l'ancienne au même geste.</summary>
    /// <param name="id">Identifiant de l'affectation à archiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpDelete("{id:guid}")]
    [RequierPermission("affectation_enseignant.creer")]
    public async Task<IActionResult> Archiver(Guid id, CancellationToken ct)
    {
        await _mediateur.Send(new ArchiverAffectationEnseignantCommand(_utilisateurCourant.EtablissementId!.Value, id), ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer une affectation d'enseignant.</summary>
/// <param name="EnseignantId">Identifiant de l'enseignant.</param>
/// <param name="ClasseId">Identifiant de la classe.</param>
/// <param name="MatiereId">Identifiant de la matière.</param>
/// <param name="AnneeScolaireId">Identifiant de l'année scolaire.</param>
/// <param name="Coefficient">Coefficient de la matière (optionnel).</param>
/// <param name="HeuresParSemaine">Nombre d'heures par semaine (optionnel).</param>
/// <param name="ProfesseurPrincipal">Indique si l'enseignant est professeur principal de la classe.</param>
public sealed record CreerAffectationEnseignantRequeteApi(
    Guid EnseignantId, Guid ClasseId, Guid MatiereId, Guid AnneeScolaireId,
    decimal? Coefficient, decimal? HeuresParSemaine, bool ProfesseurPrincipal);
