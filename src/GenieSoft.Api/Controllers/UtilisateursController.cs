using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Utilisateurs.Commands.ChangerMonMotDePasse;
using GenieSoft.Application.Utilisateurs.Commands.CreerUtilisateur;
using GenieSoft.Application.Utilisateurs.Commands.ReinitialiserMotDePasse;
using GenieSoft.Application.Utilisateurs.Queries.ObtenirUtilisateurs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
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
        var commande = new CreerUtilisateurCommand(_utilisateurCourant.EtablissementId!.Value, requete.NomUtilisateur, requete.MotDePasse, requete.NomComplet, _utilisateurCourant.UtilisateurId);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Change le mot de passe de l'utilisateur connecté (vérifie l'ancien). Utilisable même si un changement est exigé. L'identité provient du jeton.</summary>
    /// <param name="requete">L'ancien et le nouveau mot de passe.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>204 en cas de succès.</returns>
    [HttpPost("moi/mot-de-passe")]
    [Authorize]
    public async Task<IActionResult> ChangerMonMotDePasse(ChangerMonMotDePasseRequeteApi requete, CancellationToken ct)
    {
        var utilisateurId = _utilisateurCourant.UtilisateurId;
        var etablissementId = _utilisateurCourant.EtablissementId;
        if (utilisateurId is null || etablissementId is null)
            return Unauthorized();

        await _mediateur.Send(new ChangerMonMotDePasseCommand(etablissementId.Value, utilisateurId.Value, requete.MotDePasseActuel, requete.NouveauMotDePasse), ct);
        return NoContent();
    }

    /// <summary>Réinitialise le mot de passe d'un utilisateur de l'établissement avec un mot de passe temporaire (changement exigé à la connexion). Nécessite la permission 'utilisateur.modifier'.</summary>
    /// <param name="id">Identifiant de l'utilisateur ciblé.</param>
    /// <param name="requete">Le mot de passe temporaire.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>204 en cas de succès.</returns>
    [HttpPost("{id:guid}/reinitialiser-mot-de-passe")]
    [RequierPermission("utilisateur.modifier")]
    public async Task<IActionResult> ReinitialiserMotDePasse(Guid id, ReinitialiserMotDePasseRequeteApi requete, CancellationToken ct)
    {
        var commande = new ReinitialiserMotDePasseCommand(_utilisateurCourant.EtablissementId!.Value, id, requete.MotDePasseTemporaire, _utilisateurCourant.UtilisateurId!.Value);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer un nouvel utilisateur.</summary>
/// <param name="NomUtilisateur">Nom d'utilisateur unique pour la connexion.</param>
/// <param name="MotDePasse">Mot de passe initial de l'utilisateur.</param>
/// <param name="NomComplet">Nom complet de l'utilisateur (prénom et nom).</param>
public sealed record CreerUtilisateurRequeteApi(string NomUtilisateur, string MotDePasse, string NomComplet);

/// <summary>Corps de la requête pour changer son propre mot de passe.</summary>
/// <param name="MotDePasseActuel">Mot de passe actuel.</param>
/// <param name="NouveauMotDePasse">Nouveau mot de passe (12 caractères minimum, différent de l'actuel).</param>
public sealed record ChangerMonMotDePasseRequeteApi(string MotDePasseActuel, string NouveauMotDePasse);

/// <summary>Corps de la requête pour réinitialiser le mot de passe d'un utilisateur.</summary>
/// <param name="MotDePasseTemporaire">Mot de passe temporaire (12 caractères minimum) à communiquer à l'utilisateur.</param>
public sealed record ReinitialiserMotDePasseRequeteApi(string MotDePasseTemporaire);
