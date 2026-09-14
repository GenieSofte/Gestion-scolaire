using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.MotifsAbsence.Commands.CreerMotifAbsence;
using GenieSoft.Application.MotifsAbsence.Queries.ObtenirMotifsAbsence;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les motifs d'absence des élèves dans l'établissement.</summary>
[ApiController]
[Route("api/motifs-absence")]
public sealed class MotifsAbsenceController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="MotifsAbsenceController"/>.</summary>
    public MotifsAbsenceController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les motifs d'absence de l'établissement courant. Requiert la permission "motif_absence.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des motifs d'absence correspondants.</returns>
    [HttpGet]
    [RequierPermission("motif_absence.consulter")]
    public async Task<ActionResult<IReadOnlyList<MotifAbsenceDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirMotifsAbsenceQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre un nouveau motif d'absence. Requiert la permission "motif_absence.creer".</summary>
    /// <param name="requete">Les données du motif d'absence à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du motif d'absence créé.</returns>
    [HttpPost]
    [RequierPermission("motif_absence.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerMotifAbsenceRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerMotifAbsenceCommand(requete.Code, requete.Libelle, Systeme: false, _utilisateurCourant.EtablissementId!.Value);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer un nouveau motif d'absence.</summary>
/// <param name="Code">Code d'identification du motif (ex. "MALADIE", "JUSTIFIEE", "INJUSTIFIEE").</param>
/// <param name="Libelle">Libellé ou description du motif d'absence.</param>
public sealed record CreerMotifAbsenceRequeteApi(string Code, string Libelle);
