using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Utilisateurs.Commands.AssignerRoleUtilisateur;
using GenieSoft.Application.Utilisateurs.Commands.TransmettreAdministrationPrincipale;
using GenieSoft.Application.Utilisateurs.Commands.ChangerMonMotDePasse;
using GenieSoft.Application.Utilisateurs.Commands.ChangerStatutActifUtilisateur;
using GenieSoft.Application.Utilisateurs.Commands.CreerUtilisateur;
using GenieSoft.Application.Utilisateurs.Commands.GenererCodesSecours;
using GenieSoft.Application.Utilisateurs.Commands.ReinitialiserMotDePasse;
using GenieSoft.Application.Utilisateurs.Queries.ObtenirEtatCodesSecours;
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

    /// <summary>Crée un nouvel utilisateur dans l'établissement avec un mot de passe temporaire généré par le
    /// serveur (RAPPORT.md §62 — l'appelant n'en fournit plus). Nécessite la permission 'utilisateur.creer'.</summary>
    /// <param name="requete">Les données de l'utilisateur à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant créé et le mot de passe temporaire, à transmettre immédiatement à l'utilisateur (non récupérable ensuite).</returns>
    [HttpPost]
    [RequierPermission("utilisateur.creer")]
    public async Task<ActionResult<CreerUtilisateurResult>> Creer(CreerUtilisateurRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerUtilisateurCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.NomUtilisateur, requete.NomComplet, requete.RoleId, requete.Telephone, requete.Email,
            _utilisateurCourant.UtilisateurId, requete.EnseignantId);
        var resultat = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id = resultat.Id }, resultat);
    }

    /// <summary>Change le mot de passe de l'utilisateur connecté (vérifie l'ancien). Utilisable même si un changement est exigé. L'identité provient du jeton.</summary>
    /// <param name="requete">L'ancien et le nouveau mot de passe.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Un nouveau jeton : l'ancien, comme tous ceux déjà émis pour ce compte, n'est plus accepté.</returns>
    [HttpPost("moi/mot-de-passe")]
    [Authorize]
    public async Task<ActionResult<ChangerMonMotDePasseResult>> ChangerMonMotDePasse(ChangerMonMotDePasseRequeteApi requete, CancellationToken ct)
    {
        var utilisateurId = _utilisateurCourant.UtilisateurId;
        var etablissementId = _utilisateurCourant.EtablissementId;
        if (utilisateurId is null || etablissementId is null)
            return Unauthorized();

        var resultat = await _mediateur.Send(new ChangerMonMotDePasseCommand(etablissementId.Value, utilisateurId.Value, requete.MotDePasseActuel, requete.NouveauMotDePasse), ct);
        return Ok(resultat);
    }

    /// <summary>Codes de secours du compte connecté : combien restent, et depuis quand. Réservé aux administrateurs
    /// (permission 'utilisateur.modifier', la même que pour réinitialiser le mot de passe des autres).</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Le nombre de codes restants et la date de la série.</returns>
    [HttpGet("moi/codes-secours")]
    [RequierPermission("utilisateur.modifier")]
    public async Task<ActionResult<EtatCodesSecoursDto>> ObtenirEtatCodesSecours(CancellationToken ct)
    {
        var etat = await _mediateur.Send(new ObtenirEtatCodesSecoursQuery(_utilisateurCourant.EtablissementId!.Value, _utilisateurCourant.UtilisateurId!.Value), ct);
        return Ok(etat);
    }

    /// <summary>Nouvelle série de 10 codes de secours pour le compte connecté (l'ancienne est annulée), confirmée par son mot de passe.</summary>
    /// <param name="requete">Le mot de passe actuel.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Les codes en clair, rendus une seule fois.</returns>
    [HttpPost("moi/codes-secours")]
    [RequierPermission("utilisateur.modifier")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<GenererCodesSecoursResult>> GenererCodesSecours(GenererCodesSecoursRequeteApi requete, CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new GenererCodesSecoursCommand(
            _utilisateurCourant.EtablissementId!.Value, _utilisateurCourant.UtilisateurId!.Value, requete.MotDePasseActuel), ct);
        return Ok(resultat);
    }

    /// <summary>Réinitialise le mot de passe d'un utilisateur de l'établissement avec un mot de passe temporaire
    /// généré par le serveur (changement exigé à la connexion). Nécessite la permission 'utilisateur.modifier'.</summary>
    /// <param name="id">Identifiant de l'utilisateur ciblé.</param>
    /// <param name="requete">Corps de la requête de réinitialisation.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Le mot de passe temporaire généré, à transmettre immédiatement à l'utilisateur (non récupérable ensuite).</returns>
    [HttpPost("{id:guid}/reinitialiser-mot-de-passe")]
    [RequierPermission("utilisateur.modifier")]
    public async Task<ActionResult<ReinitialiserMotDePasseResult>> ReinitialiserMotDePasse(Guid id, ReinitialiserMotDePasseRequeteApi requete, CancellationToken ct)
    {
        var commande = new ReinitialiserMotDePasseCommand(_utilisateurCourant.EtablissementId!.Value, id, _utilisateurCourant.UtilisateurId!.Value, requete.MotDePasseAdministrateur);
        var resultat = await _mediateur.Send(commande, ct);
        return Ok(resultat);
    }

    /// <summary>Active ou désactive un utilisateur de l'établissement. Nécessite la permission 'utilisateur.desactiver'.</summary>
    /// <param name="id">Identifiant de l'utilisateur ciblé.</param>
    /// <param name="requete">Le nouveau statut actif/inactif.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>204 en cas de succès.</returns>
    [HttpPut("{id:guid}/statut")]
    [RequierPermission("utilisateur.desactiver")]
    public async Task<IActionResult> ChangerStatut(Guid id, ChangerStatutActifUtilisateurRequeteApi requete, CancellationToken ct)
    {
        var commande = new ChangerStatutActifUtilisateurCommand(_utilisateurCourant.EtablissementId!.Value, id, requete.Actif, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Attribue (ou remplace) le rôle principal d'un utilisateur. Nécessite la permission
    /// 'utilisateur.modifier'. Un utilisateur n'a qu'un seul rôle à la fois — tout rôle déjà attribué
    /// est remplacé, jamais cumulé.</summary>
    /// <param name="id">Identifiant de l'utilisateur ciblé.</param>
    /// <param name="requete">Le nouveau rôle.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>204 en cas de succès.</returns>
    [HttpPut("{id:guid}/role")]
    [RequierPermission("utilisateur.modifier")]
    public async Task<IActionResult> AssignerRole(Guid id, AssignerRoleUtilisateurRequeteApi requete, CancellationToken ct)
    {
        var commande = new AssignerRoleUtilisateurCommand(_utilisateurCourant.EtablissementId!.Value, id, requete.RoleId, _utilisateurCourant.UtilisateurId);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>L'administrateur principal transmet son titre à un autre administrateur actif (RAPPORT.md §154), confirmé par son mot
    /// de passe. Le serveur refuse si l'appelant n'est pas l'administrateur principal.</summary>
    /// <param name="requete">Le successeur et le mot de passe de l'appelant.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>204 en cas de succès.</returns>
    [HttpPost("moi/transmettre-administration-principale")]
    [RequierPermission("utilisateur.modifier")]
    public async Task<IActionResult> TransmettreAdministrationPrincipale(TransmettreAdministrationPrincipaleRequeteApi requete, CancellationToken ct)
    {
        await _mediateur.Send(new TransmettreAdministrationPrincipaleCommand(
            _utilisateurCourant.EtablissementId!.Value, _utilisateurCourant.UtilisateurId!.Value, requete.SuccesseurId, requete.MotDePasse), ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer un nouvel utilisateur. Le mot de passe n'est plus fourni ici depuis
/// le 2026-10-06 (RAPPORT.md §62) — il est généré par le serveur et rendu dans <see cref="CreerUtilisateurResult"/>.</summary>
/// <param name="NomUtilisateur">Nom d'utilisateur unique pour la connexion.</param>
/// <param name="NomComplet">Nom complet de l'utilisateur (prénom et nom).</param>
/// <param name="RoleId">Rôle attribué à la création (obligatoire depuis le 2026-10-07, audit RBAC).</param>
/// <param name="Telephone">Numéro de téléphone (optionnel).</param>
/// <param name="Email">Adresse courriel (optionnel).</param>
/// <param name="EnseignantId">Enseignant lié au compte (optionnel).</param>
public sealed record CreerUtilisateurRequeteApi(
    string NomUtilisateur, string NomComplet, Guid RoleId, string? Telephone = null, string? Email = null, Guid? EnseignantId = null);

/// <summary>Corps de la requête pour changer son propre mot de passe.</summary>
/// <param name="MotDePasseActuel">Mot de passe actuel.</param>
/// <param name="NouveauMotDePasse">Nouveau mot de passe (12 caractères minimum, différent de l'actuel).</param>
public sealed record ChangerMonMotDePasseRequeteApi(string MotDePasseActuel, string NouveauMotDePasse);

/// <summary>Corps de POST /api/utilisateurs/{id}/reinitialiser-mot-de-passe.</summary>
/// <param name="MotDePasseAdministrateur">Mot de passe de l'administrateur connecté, revérifié avant toute réinitialisation.</param>
public sealed record ReinitialiserMotDePasseRequeteApi(string MotDePasseAdministrateur);

/// <summary>Corps de POST /api/utilisateurs/moi/codes-secours.</summary>
/// <param name="MotDePasseActuel">Mot de passe du compte connecté.</param>
public sealed record GenererCodesSecoursRequeteApi(string MotDePasseActuel);

/// <summary>Corps de la requête pour activer/désactiver un utilisateur.</summary>
/// <param name="Actif">Nouveau statut actif (true) ou désactivé (false).</param>
public sealed record ChangerStatutActifUtilisateurRequeteApi(bool Actif);

/// <summary>Corps de la requête pour attribuer un rôle.</summary>
/// <param name="RoleId">Identifiant du rôle à attribuer.</param>
public sealed record AssignerRoleUtilisateurRequeteApi(Guid RoleId);

/// <summary>Corps de la transmission du titre d'administrateur principal.</summary>
/// <param name="SuccesseurId">L'administrateur actif qui reçoit le titre.</param>
/// <param name="MotDePasse">Le mot de passe de l'administrateur principal actuel, pour confirmer.</param>
public sealed record TransmettreAdministrationPrincipaleRequeteApi(Guid SuccesseurId, string MotDePasse);
