using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Tuteurs.Commands.CreerTuteur;
using GenieSoft.Application.Tuteurs.Queries.ObtenirTuteurs;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les tuteurs (parents ou responsables légaux) des élèves.</summary>
[ApiController]
[Route("api/tuteurs")]
public sealed class TuteursController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="TuteursController"/>.</summary>
    public TuteursController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste tous les tuteurs de l'établissement courant. Nécessite la permission 'tuteur.consulter'.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des tuteurs.</returns>
    [HttpGet]
    [RequierPermission("tuteur.consulter")]
    public async Task<ActionResult<IReadOnlyList<TuteurDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirTuteursQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Crée un nouveau tuteur. Nécessite la permission 'tuteur.creer'.</summary>
    /// <param name="requete">Les données du tuteur à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du tuteur créé.</returns>
    [HttpPost]
    [RequierPermission("tuteur.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerTuteurRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerTuteurCommand(_utilisateurCourant.EtablissementId!.Value, requete.Prenom, requete.Nom,
            requete.TelephonePrincipal, requete.LienParente, requete.TelephoneSecondaire, requete.EstPayeur);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer un tuteur.</summary>
/// <param name="Prenom">Prénom du tuteur.</param>
/// <param name="Nom">Nom de famille du tuteur.</param>
/// <param name="TelephonePrincipal">Numéro de téléphone principal du tuteur.</param>
/// <param name="LienParente">Lien de parenté avec l'élève (ex. "père", "mère", "grand-mère").</param>
/// <param name="TelephoneSecondaire">Numéro de téléphone secondaire du tuteur (optionnel).</param>
/// <param name="EstPayeur">Indique si ce tuteur est responsable du paiement des frais.</param>
public sealed record CreerTuteurRequeteApi(string Prenom, string Nom, string TelephonePrincipal, string? LienParente, string? TelephoneSecondaire, bool EstPayeur);
