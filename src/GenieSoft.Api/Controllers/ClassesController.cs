using GenieSoft.Api.Authorization;
using GenieSoft.Application.Classes.Commands.CreerClasse;
using GenieSoft.Application.Classes.Queries.ObtenirClasses;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les classes de l'établissement.</summary>
[ApiController]
[Route("api/classes")]
public sealed class ClassesController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="ClassesController"/>.</summary>
    public ClassesController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les classes de l'établissement courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des classes.</returns>
    [HttpGet]
    [RequierPermission("classe.consulter")]
    public async Task<ActionResult<IReadOnlyList<ClasseDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirClassesQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Crée une nouvelle classe dans l'établissement courant.</summary>
    /// <param name="requete">Les données de la classe à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de la classe créée.</returns>
    [HttpPost]
    [RequierPermission("classe.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerClasseRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerClasseCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.Nom, requete.NiveauClasseId, requete.AnneeScolaireId,
            requete.Cycle, requete.TypeEnseignement, requete.FiliereId, requete.Capacite);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer une classe.</summary>
/// <param name="Nom">Nom de la classe (ex. "6A", "Terminale S1").</param>
/// <param name="NiveauClasseId">Identifiant du niveau de classe (ex. 6ème, 5ème, etc.).</param>
/// <param name="AnneeScolaireId">Identifiant de l'année scolaire concernée.</param>
/// <param name="Cycle">Cycle pédagogique de la classe (ex. primaire, secondaire 1er cycle, secondaire 2ème cycle).</param>
/// <param name="TypeEnseignement">Type d'enseignement de la classe (ex. général, technique, professionnel).</param>
/// <param name="FiliereId">Identifiant de la filière optionnelle (ex. sciences, lettres, technologie).</param>
/// <param name="Capacite">Capacité maximale d'élèves de la classe (optionnelle).</param>
public sealed record CreerClasseRequeteApi(
    string Nom, Guid NiveauClasseId, Guid AnneeScolaireId, Cycle Cycle, TypeEnseignement TypeEnseignement,
    Guid? FiliereId, int? Capacite);
