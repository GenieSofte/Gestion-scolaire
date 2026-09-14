using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.HistoriqueScolaire.Commands.CreerHistoriqueScolaire;
using GenieSoft.Application.HistoriqueScolaire.Queries.ObtenirHistoriqueScolaire;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère l'historique scolaire des élèves dans l'établissement.</summary>
[ApiController]
[Route("api/historique-scolaire")]
public sealed class HistoriqueScolaireController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="HistoriqueScolaireController"/>.</summary>
    public HistoriqueScolaireController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste l'historique scolaire de l'établissement courant. Requiert la permission "historique_scolaire.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des historiques scolaires correspondants.</returns>
    [HttpGet]
    [RequierPermission("historique_scolaire.consulter")]
    public async Task<ActionResult<IReadOnlyList<HistoriqueScolaireDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirHistoriqueScolaireQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre un nouvel historique scolaire pour un élève. Requiert la permission "historique_scolaire.creer".</summary>
    /// <param name="requete">Les données d'historique à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'historique scolaire créé.</returns>
    [HttpPost]
    [RequierPermission("historique_scolaire.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerHistoriqueScolaireRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerHistoriqueScolaireCommand(_utilisateurCourant.EtablissementId!.Value, requete.EleveId,
            requete.AnneeScolaire, requete.NomEtablissement, requete.NiveauClasse, requete.MoyenneGenerale, requete.Rang, requete.Decision);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer un nouvel historique scolaire.</summary>
/// <param name="EleveId">Identifiant de l'élève concerné.</param>
/// <param name="AnneeScolaire">Année scolaire couverte par cet historique.</param>
/// <param name="NomEtablissement">Nom de l'établissement où l'élève était inscrit.</param>
/// <param name="NiveauClasse">Niveau ou classe suivi par l'élève.</param>
/// <param name="MoyenneGenerale">Moyenne générale obtenue durant l'année (optionnelle).</param>
/// <param name="Rang">Rang de l'élève dans sa classe (optionnel).</param>
/// <param name="Decision">Décision concernant l'élève (ex. "admis", "redoublement", etc.) (optionnelle).</param>
public sealed record CreerHistoriqueScolaireRequeteApi(
    Guid EleveId, string AnneeScolaire, string NomEtablissement, string NiveauClasse, decimal? MoyenneGenerale, int? Rang, string? Decision);
