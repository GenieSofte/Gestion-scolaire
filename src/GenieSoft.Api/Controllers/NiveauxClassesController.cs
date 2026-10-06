using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.NiveauxClasses.Commands.ArchiverNiveauClasse;
using GenieSoft.Application.NiveauxClasses.Commands.CreerNiveauClasse;
using GenieSoft.Application.NiveauxClasses.Commands.ModifierNiveauClasse;
using GenieSoft.Application.NiveauxClasses.Queries.ObtenirNiveauxClasses;
using GenieSoft.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les niveaux de classe (grades scolaires) de l'établissement.</summary>
[ApiController]
[Route("api/niveaux-classes")]
public sealed class NiveauxClassesController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="NiveauxClassesController"/>.</summary>
    public NiveauxClassesController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les niveaux de classe de l'établissement courant. Requiert la permission "niveau_classe.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des niveaux de classe correspondants.</returns>
    [HttpGet]
    [RequierPermission("niveau_classe.consulter")]
    public async Task<ActionResult<IReadOnlyList<NiveauClasseDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirNiveauxClassesQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre un nouveau niveau de classe. Requiert la permission "niveau_classe.creer".</summary>
    /// <param name="requete">Les données du niveau de classe à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du niveau de classe créé.</returns>
    [HttpPost]
    [RequierPermission("niveau_classe.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerNiveauClasseRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerNiveauClasseCommand(_utilisateurCourant.EtablissementId!.Value, requete.Nom, requete.Cycle, requete.TypeExamenAssocie);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Renomme un niveau de classe existant. Le cycle n'est pas modifiable. Requiert la permission "niveau_classe.modifier".</summary>
    /// <param name="id">Identifiant du niveau de classe à modifier.</param>
    /// <param name="requete">Les nouvelles données du niveau de classe.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPut("{id:guid}")]
    [RequierPermission("niveau_classe.modifier")]
    public async Task<IActionResult> Modifier(Guid id, ModifierNiveauClasseRequeteApi requete, CancellationToken ct)
    {
        var commande = new ModifierNiveauClasseCommand(_utilisateurCourant.EtablissementId!.Value, id, requete.Nom, requete.TypeExamenAssocie);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Archive (supprime logiquement) un niveau de classe. Requiert la permission "niveau_classe.archiver".</summary>
    /// <param name="id">Identifiant du niveau de classe à archiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpDelete("{id:guid}")]
    [RequierPermission("niveau_classe.archiver")]
    public async Task<IActionResult> Archiver(Guid id, CancellationToken ct)
    {
        var commande = new ArchiverNiveauClasseCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer un nouveau niveau de classe.</summary>
/// <param name="Nom">Nom du niveau de classe (ex. "6ème", "5ème", "4ème", "3ème").</param>
/// <param name="Cycle">Cycle auquel appartient ce niveau de classe.</param>
/// <param name="TypeExamenAssocie">Examen national préparé par ce niveau, le cas échéant (ex. "3ème" → Bepc).</param>
public sealed record CreerNiveauClasseRequeteApi(string Nom, Cycle Cycle, TypeExamen? TypeExamenAssocie = null);

/// <summary>Corps de la requête pour renommer un niveau de classe existant.</summary>
/// <param name="Nom">Nouveau nom du niveau de classe.</param>
/// <param name="TypeExamenAssocie">Examen national préparé par ce niveau, le cas échéant.</param>
public sealed record ModifierNiveauClasseRequeteApi(string Nom, TypeExamen? TypeExamenAssocie = null);
