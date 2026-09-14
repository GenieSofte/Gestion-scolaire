using GenieSoft.Api.Authorization;
using GenieSoft.Application.AnneesScolaires.Commands.CreerAnneeScolaire;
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
}

/// <summary>Corps de la requête pour créer une année scolaire.</summary>
/// <param name="Libelle">Libellé de l'année scolaire (ex. "2024-2025").</param>
/// <param name="DateDebut">Date de début de l'année scolaire.</param>
/// <param name="DateFin">Date de fin de l'année scolaire.</param>
public sealed record CreerAnneeScolaireRequeteApi(string Libelle, DateTime DateDebut, DateTime DateFin);
