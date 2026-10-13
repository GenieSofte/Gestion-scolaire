using GenieSoft.Api.Authorization;
using GenieSoft.Application.Appareils.Commands.CreerAppareil;
using GenieSoft.Application.Appareils.Commands.EnregistrerContactLicenceAppareil;
using GenieSoft.Application.Appareils.Queries.ObtenirAppareils;
using GenieSoft.Application.Appareils.Queries.ObtenirStatutLicenceAppareil;
using GenieSoft.Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les appareils scolaires de l'établissement.</summary>
[ApiController]
[Route("api/appareils")]
public sealed class AppareilsController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="AppareilsController"/>.</summary>
    public AppareilsController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les appareils de l'établissement courant.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des appareils scolaires.</returns>
    [HttpGet]
    [RequierPermission("appareil.consulter")]
    public async Task<ActionResult<IReadOnlyList<AppareilDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirAppareilsQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Crée un nouvel appareil scolaire.</summary>
    /// <param name="requete">Les données de l'appareil à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'appareil créé.</returns>
    [HttpPost]
    [RequierPermission("appareil.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerAppareilRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerAppareilCommand(requete.AppareilId, _utilisateurCourant.EtablissementId!.Value, requete.NomAppareil, requete.TypeAppareil, requete.EmpreinteMaterielle);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Enregistre ou met à jour le contact d'un appareil (identifiant, nom, type,
    /// empreinte matérielle) et renvoie son statut de licence — appelé par ConnexionViewModel
    /// à CHAQUE connexion (pas seulement la première), pour s'auto-réparer si l'appareil n'a
    /// jamais été vu par le serveur. Accessible à tout utilisateur authentifié de
    /// l'établissement : AUCUNE permission métier requise (contrairement au reste de ce
    /// contrôleur) — c'est une vérification du poste lui-même, pas une action sur les
    /// données de l'établissement ; la dépendre d'une permission RBAC configurable par
    /// établissement aurait pu bloquer indéfiniment un poste utilisé par un rôle non-admin
    /// (défaut C2 de la revue finale du 2026-10-13). La frontière de sécurité est la
    /// revendication etablissement_id du jeton JWT, comme pour tout le reste de l'Api.</summary>
    /// <param name="requete">Les données de contact de l'appareil.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPost("licence")]
    [Authorize]
    public async Task<ActionResult<StatutLicenceAppareilDto>> EnregistrerContactLicence(EnregistrerContactLicenceRequeteApi requete, CancellationToken ct)
    {
        var commande = new EnregistrerContactLicenceAppareilCommand(
            requete.AppareilId, _utilisateurCourant.EtablissementId!.Value, requete.NomAppareil, requete.TypeAppareil, requete.EmpreinteMaterielle);
        var resultat = await _mediateur.Send(commande, ct);
        return Ok(resultat);
    }
}

/// <summary>Corps de la requête pour créer un appareil scolaire.</summary>
/// <param name="AppareilId">Identifiant de l'appareil, déjà généré côté client (réutilisé tel quel, jamais régénéré côté serveur). Idempotent : un appel répété avec le même identifiant ne crée pas de doublon.</param>
/// <param name="NomAppareil">Nom de l'appareil.</param>
/// <param name="TypeAppareil">Type ou catégorie de l'appareil (ex. "vidéoprojecteur", "tableau interactif").</param>
/// <param name="EmpreinteMaterielle">Empreinte matérielle du poste, capturée côté client (optionnelle).</param>
public sealed record CreerAppareilRequeteApi(Guid AppareilId, string NomAppareil, string TypeAppareil, string? EmpreinteMaterielle = null);

/// <summary>Corps de la requête pour enregistrer le contact d'un appareil et lire son
/// statut de licence.</summary>
public sealed record EnregistrerContactLicenceRequeteApi(Guid AppareilId, string NomAppareil, string TypeAppareil, string? EmpreinteMaterielle);
