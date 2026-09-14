using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Utilisateurs.Commands.CreerUtilisateur;
using GenieSoft.Application.Utilisateurs.Queries.ObtenirUtilisateurs;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les utilisateurs du système (enseignants, administrateurs, agents) de l'établissement.</summary>
[ApiController]
[Route("api/utilisateurs")]
public sealed class UtilisateursController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="UtilisateursController"/>.</summary>
    public UtilisateursController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste tous les utilisateurs de l'établissement courant. Nécessite la permission 'utilisateur.consulter'.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des utilisateurs en résumé.</returns>
    [HttpGet]
    [RequierPermission("utilisateur.consulter")]
    public async Task<ActionResult<IReadOnlyList<UtilisateurResumeDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirUtilisateursQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Crée un nouvel utilisateur dans l'établissement. Nécessite la permission 'utilisateur.creer'.</summary>
    /// <param name="requete">Les données de l'utilisateur à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'utilisateur créé.</returns>
    [HttpPost]
    [RequierPermission("utilisateur.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerUtilisateurRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerUtilisateurCommand(_utilisateurCourant.EtablissementId!.Value, requete.NomUtilisateur, requete.MotDePasse, requete.NomComplet);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer un nouvel utilisateur.</summary>
/// <param name="NomUtilisateur">Nom d'utilisateur unique pour la connexion.</param>
/// <param name="MotDePasse">Mot de passe initial de l'utilisateur.</param>
/// <param name="NomComplet">Nom complet de l'utilisateur (prénom et nom).</param>
public sealed record CreerUtilisateurRequeteApi(string NomUtilisateur, string MotDePasse, string NomComplet);
