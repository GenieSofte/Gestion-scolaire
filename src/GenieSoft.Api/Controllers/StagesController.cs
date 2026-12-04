using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Stages.Commands.ArchiverStage;
using GenieSoft.Application.Stages.Commands.CreerStage;
using GenieSoft.Application.Stages.Commands.ModifierStage;
using GenieSoft.Application.Stages.Commands.ReactiverStage;
using GenieSoft.Application.Stages.Queries.ObtenirStages;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les stages en entreprise des élèves de filière professionnelle.</summary>
[ApiController]
[Route("api/stages")]
public sealed class StagesController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Construit le contrôleur avec ses dépendances injectées.</summary>
    public StagesController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les stages avec filtres optionnels par élève, classe ou année scolaire. Requiert la permission "stage.consulter".</summary>
    [HttpGet]
    [RequierPermission("stage.consulter")]
    public async Task<ActionResult<IReadOnlyList<StageDto>>> ObtenirListe(
        [FromQuery] Guid? eleveId, [FromQuery] Guid? classeId, [FromQuery] Guid? anneeScolaireId, CancellationToken ct)
    {
        var resultat = await _mediateur.Send(
            new ObtenirStagesQuery(_utilisateurCourant.EtablissementId!.Value, eleveId, classeId, anneeScolaireId), ct);
        return Ok(resultat);
    }

    /// <summary>Crée un nouveau stage. Requiert la permission "stage.creer".</summary>
    [HttpPost]
    [RequierPermission("stage.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerStageRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerStageCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.EleveId, requete.ClasseId, requete.AnneeScolaireId,
            requete.NomEntreprise, requete.AdresseEntreprise, requete.ThemeStage, requete.EnseignantTuteurId,
            requete.NomMaitreStage, requete.TelephoneMaitreStage, requete.EmailMaitreStage, requete.DateDebut, requete.DateFin);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Modifie un stage existant. Retourne 404 si le stage n'existe pas dans l'établissement courant. Requiert la permission "stage.modifier".</summary>
    [HttpPut("{id:guid}")]
    [RequierPermission("stage.modifier")]
    public async Task<IActionResult> Modifier(Guid id, ModifierStageRequeteApi requete, CancellationToken ct)
    {
        var commande = new ModifierStageCommand(
            _utilisateurCourant.EtablissementId!.Value, id, requete.NomEntreprise, requete.AdresseEntreprise, requete.ThemeStage,
            requete.EnseignantTuteurId, requete.NomMaitreStage, requete.TelephoneMaitreStage, requete.EmailMaitreStage,
            requete.DateDebut, requete.DateFin, requete.NoteFinale, requete.Appreciation);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Archive (supprime logiquement) un stage. Requiert la permission "stage.archiver".</summary>
    [HttpDelete("{id:guid}")]
    [RequierPermission("stage.archiver")]
    public async Task<IActionResult> Archiver(Guid id, CancellationToken ct)
    {
        await _mediateur.Send(new ArchiverStageCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId), ct);
        return NoContent();
    }

    /// <summary>Annule l'archivage d'un stage. Même permission que l'archivage
    /// ("stage.archiver" — aucun rôle ne détient de permission "stage.reactiver" séparée,
    /// même convention que Classe/Matière).</summary>
    [HttpPost("{id:guid}/reactiver")]
    [RequierPermission("stage.archiver")]
    public async Task<IActionResult> Reactiver(Guid id, CancellationToken ct)
    {
        await _mediateur.Send(new ReactiverStageCommand(_utilisateurCourant.EtablissementId!.Value, id), ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer un stage.</summary>
public sealed record CreerStageRequeteApi(
    Guid EleveId, Guid ClasseId, Guid AnneeScolaireId, string NomEntreprise, string? AdresseEntreprise, string ThemeStage,
    Guid EnseignantTuteurId, string NomMaitreStage, string? TelephoneMaitreStage, string? EmailMaitreStage,
    DateTime DateDebut, DateTime DateFin);

/// <summary>Corps de la requête pour modifier un stage.</summary>
public sealed record ModifierStageRequeteApi(
    string NomEntreprise, string? AdresseEntreprise, string ThemeStage, Guid EnseignantTuteurId,
    string NomMaitreStage, string? TelephoneMaitreStage, string? EmailMaitreStage,
    DateTime DateDebut, DateTime DateFin, decimal? NoteFinale, string? Appreciation);
