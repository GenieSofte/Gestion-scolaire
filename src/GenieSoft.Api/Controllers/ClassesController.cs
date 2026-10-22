using GenieSoft.Api.Authorization;
using GenieSoft.Application.Classes.Commands.ArchiverClasse;
using GenieSoft.Application.Classes.Commands.CreerClasse;
using GenieSoft.Application.Classes.Commands.DupliquerStructureAnneeScolaire;
using GenieSoft.Application.Classes.Commands.ModifierClasse;
using GenieSoft.Application.Classes.Commands.ReactiverClasse;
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
            requete.Cycle, requete.TypeEnseignement, requete.FiliereId, requete.Capacite, requete.Salle);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Modifie une classe existante (nom, cycle, effectif maximum, salle habituelle).
    /// Niveau, année scolaire, filière et type d'enseignement ne changent pas ici — attributs
    /// structurels, pas descriptifs (voir Classe.Modifier). Retourne 404 si la classe n'existe
    /// pas dans l'établissement courant. Requiert la permission "classe.modifier".</summary>
    /// <param name="id">Identifiant de la classe à modifier.</param>
    /// <param name="requete">Les données mises à jour de la classe.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Pas de contenu en cas de succès.</returns>
    [HttpPut("{id:guid}")]
    [RequierPermission("classe.modifier")]
    public async Task<IActionResult> Modifier(Guid id, ModifierClasseRequeteApi requete, CancellationToken ct)
    {
        var commande = new ModifierClasseCommand(
            _utilisateurCourant.EtablissementId!.Value, id, requete.Nom, requete.Cycle, requete.Capacite, requete.Salle);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Archive (supprime logiquement) une classe. Requiert la permission "classe.archiver".</summary>
    /// <param name="id">Identifiant de la classe à archiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpDelete("{id:guid}")]
    [RequierPermission("classe.archiver")]
    public async Task<IActionResult> Archiver(Guid id, CancellationToken ct)
    {
        var commande = new ArchiverClasseCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Annule l'archivage d'une classe. Même permission que l'archivage ("classe.archiver") :
    /// aucun rôle ne détient de permission "classe.reactiver" séparée (même convention que
    /// ReactiverEtablissement, qui réutilise "etablissement.modifier").</summary>
    /// <param name="id">Identifiant de la classe à réactiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost("{id:guid}/reactiver")]
    [RequierPermission("classe.archiver")]
    public async Task<IActionResult> Reactiver(Guid id, CancellationToken ct)
    {
        var commande = new ReactiverClasseCommand(_utilisateurCourant.EtablissementId!.Value, id);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Duplique la structure de classes (et leurs affectations titulaires) d'une
    /// année scolaire source vers une année scolaire cible, déjà existante — Point 7.4 de
    /// l'audit. Réutilise la permission "classe.creer" : une duplication N'EST, structurellement,
    /// qu'une création de classes groupée.</summary>
    /// <param name="requete">Les identifiants des années scolaires source et cible.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Les identifiants des classes effectivement créées.</returns>
    [HttpPost("dupliquer-annee")]
    [RequierPermission("classe.creer")]
    public async Task<ActionResult<IReadOnlyList<Guid>>> DupliquerAnnee(DupliquerAnneeRequeteApi requete, CancellationToken ct)
    {
        var commande = new DupliquerStructureAnneeScolaireCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.AnneeSourceId, requete.AnneeCibleId);
        var ids = await _mediateur.Send(commande, ct);
        return Ok(ids);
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
/// <param name="Salle">Salle habituelle de la classe (optionnelle).</param>
public sealed record CreerClasseRequeteApi(
    string Nom, Guid NiveauClasseId, Guid AnneeScolaireId, Cycle Cycle, TypeEnseignement TypeEnseignement,
    Guid? FiliereId, int? Capacite, string? Salle);

/// <summary>Corps de la requête pour modifier une classe.</summary>
/// <param name="Nom">Nom de la classe.</param>
/// <param name="Cycle">Cycle pédagogique de la classe.</param>
/// <param name="Capacite">Capacité maximale d'élèves de la classe (optionnelle).</param>
/// <param name="Salle">Salle habituelle de la classe (optionnelle).</param>
public sealed record ModifierClasseRequeteApi(string Nom, Cycle Cycle, int? Capacite, string? Salle);

/// <summary>Corps de la requête pour dupliquer la structure de classes d'une année scolaire.</summary>
/// <param name="AnneeSourceId">Identifiant de l'année scolaire à dupliquer.</param>
/// <param name="AnneeCibleId">Identifiant de l'année scolaire cible, déjà existante.</param>
public sealed record DupliquerAnneeRequeteApi(Guid AnneeSourceId, Guid AnneeCibleId);
