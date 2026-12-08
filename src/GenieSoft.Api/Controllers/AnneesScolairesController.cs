using GenieSoft.Api.Authorization;
using GenieSoft.Application.AnneesScolaires.Commands.ArchiverAnneeScolaire;
using GenieSoft.Application.AnneesScolaires.Commands.ChangerStatutAnneeScolaire;
using GenieSoft.Application.AnneesScolaires.Commands.CreerAnneeScolaire;
using GenieSoft.Application.AnneesScolaires.Commands.ModifierAnneeScolaire;
using GenieSoft.Application.AnneesScolaires.Queries.ObtenirAnneesScolaires;
using GenieSoft.Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les années scolaires de l'établissement.</summary>
[ApiController]
[Route("api/annees-scolaires")]
public sealed class AnneesScolairesController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="AnneesScolairesController"/>.</summary>
    public AnneesScolairesController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les années scolaires de l'établissement courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des années scolaires.</returns>
    [HttpGet]
    [RequierPermission("annee_scolaire.consulter")]
    public async Task<ActionResult<IReadOnlyList<AnneeScolaireDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirAnneesScolairesQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Crée une nouvelle année scolaire.</summary>
    /// <param name="requete">Les données de l'année scolaire à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'année scolaire créée.</returns>
    [HttpPost]
    [RequierPermission("annee_scolaire.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerAnneeScolaireRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerAnneeScolaireCommand(_utilisateurCourant.EtablissementId!.Value, requete.Libelle, requete.DateDebut, requete.DateFin);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Modifie une année scolaire existante. Requiert la permission "annee_scolaire.modifier".</summary>
    /// <param name="id">Identifiant de l'année scolaire à modifier.</param>
    /// <param name="requete">Les nouvelles données de l'année scolaire.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPut("{id:guid}")]
    [RequierPermission("annee_scolaire.modifier")]
    public async Task<IActionResult> Modifier(Guid id, ModifierAnneeScolaireRequeteApi requete, CancellationToken ct)
    {
        var commande = new ModifierAnneeScolaireCommand(_utilisateurCourant.EtablissementId!.Value, id, requete.Libelle, requete.DateDebut, requete.DateFin);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Archive (supprime logiquement) une année scolaire. Requiert la permission "annee_scolaire.archiver".</summary>
    /// <param name="id">Identifiant de l'année scolaire à archiver.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpDelete("{id:guid}")]
    [RequierPermission("annee_scolaire.archiver")]
    public async Task<IActionResult> Archiver(Guid id, CancellationToken ct)
    {
        var commande = new ArchiverAnneeScolaireCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Travail 12a : ouvre une année en préparation (une seule année en cours par école).</summary>
    /// <param name="id">Identifiant de l'année.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost("{id:guid}/ouvrir")]
    [RequierPermission("annee_scolaire.archiver")]
    public Task<IActionResult> Ouvrir(Guid id, CancellationToken ct) => ChangerStatut(id, ActionAnneeScolaire.Ouvrir, null, ct);

    /// <summary>Travail 12a : clôture une année ; ses données passent en lecture seule.</summary>
    /// <param name="id">Identifiant de l'année.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost("{id:guid}/cloturer")]
    [RequierPermission("annee_scolaire.archiver")]
    public Task<IActionResult> Cloturer(Guid id, CancellationToken ct) => ChangerStatut(id, ActionAnneeScolaire.Cloturer, null, ct);

    /// <summary>Travail 12a : rouvre une année clôturée, avec un motif journalisé.</summary>
    /// <param name="id">Identifiant de l'année.</param>
    /// <param name="requete">Le motif de la réouverture.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost("{id:guid}/rouvrir")]
    [RequierPermission("annee_scolaire.archiver")]
    public Task<IActionResult> Rouvrir(Guid id, RouvrirAnneeScolaireRequeteApi requete, CancellationToken ct) =>
        ChangerStatut(id, ActionAnneeScolaire.Rouvrir, requete.Motif, ct, requete.MotDePasse);

    private async Task<IActionResult> ChangerStatut(Guid id, ActionAnneeScolaire action, string? motif, CancellationToken ct, string? motDePasse = null)
    {
        await _mediateur.Send(new ChangerStatutAnneeScolaireCommand(_utilisateurCourant.EtablissementId!.Value, id, action, motif, _utilisateurCourant.UtilisateurId, motDePasse), ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer une année scolaire.</summary>
/// <param name="Libelle">Libellé de l'année scolaire (ex. "2024-2025").</param>
/// <param name="DateDebut">Date de début de l'année scolaire.</param>
/// <param name="DateFin">Date de fin de l'année scolaire.</param>
public sealed record CreerAnneeScolaireRequeteApi(string Libelle, DateTime DateDebut, DateTime DateFin);

/// <summary>Corps de la requête pour modifier une année scolaire existante.</summary>
/// <param name="Libelle">Libellé de l'année scolaire.</param>
/// <param name="DateDebut">Date de début de l'année scolaire.</param>
/// <param name="DateFin">Date de fin de l'année scolaire.</param>
public sealed record ModifierAnneeScolaireRequeteApi(string Libelle, DateTime DateDebut, DateTime DateFin);

/// <summary>Corps de la requête pour rouvrir une année clôturée.</summary>
/// <param name="Motif">Pourquoi l'année est rouverte (5 à 500 caractères).</param>
/// <param name="MotDePasse">Le mot de passe du compte, retapé (Travail 24).</param>
public sealed record RouvrirAnneeScolaireRequeteApi(string Motif, string? MotDePasse = null);
