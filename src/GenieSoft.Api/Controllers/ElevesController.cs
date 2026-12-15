using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Eleves.Commands.ChangerStatutEleve;
using GenieSoft.Application.Eleves.Commands.CreerEleve;
using GenieSoft.Application.Eleves.Commands.ModifierEleve;
using GenieSoft.Application.Eleves.Queries.ObtenirEleves;
using GenieSoft.Application.Eleves.Queries.ObtenirHistoriqueStatutEleve;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les élèves de l'établissement, incluant leur création, modification de statut et suivi historique.</summary>
[ApiController]
[Route("api/eleves")]
public sealed class ElevesController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="ElevesController"/>.</summary>
    public ElevesController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les élèves de l'établissement courant. Requiert la permission "eleve.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des élèves correspondants.</returns>
    [HttpGet]
    [RequierPermission("eleve.consulter")]
    public async Task<ActionResult<IReadOnlyList<EleveDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirElevesQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre un nouvel élève dans l'établissement courant. Requiert la permission "eleve.creer".</summary>
    /// <param name="requete">Les données de l'élève à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'élève créé.</returns>
    [HttpPost]
    [RequierPermission("eleve.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerEleveRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerEleveCommand(_utilisateurCourant.EtablissementId!.Value, requete.NumeroMatricule,
            requete.Prenom, requete.Nom, requete.DateNaissance, requete.StatutEleveId, requete.Sexe,
            requete.LieuNaissance, requete.EtablissementPrecedent, requete.PhotoNomFichier, requete.Adresse);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Modifie l'identité d'un élève (Prénom/Nom/Date de naissance/Sexe/Lieu de naissance/Établissement précédent/Photo/Adresse). Matricule et statut ne changent pas ici. Retourne 404 si l'élève n'existe pas dans l'établissement courant. Requiert la permission "eleve.modifier".</summary>
    /// <param name="id">Identifiant de l'élève à modifier.</param>
    /// <param name="requete">Les nouvelles données de l'élève.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Pas de contenu en cas de succès.</returns>
    [HttpPut("{id:guid}")]
    [RequierPermission("eleve.modifier")]
    public async Task<IActionResult> Modifier(Guid id, ModifierEleveRequeteApi requete, CancellationToken ct)
    {
        var commande = new ModifierEleveCommand(
            _utilisateurCourant.EtablissementId!.Value, id, requete.Prenom, requete.Nom, requete.DateNaissance, requete.Sexe,
            requete.LieuNaissance, requete.EtablissementPrecedent, requete.PhotoNomFichier, requete.Adresse);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Modifie le statut d'un élève. Retourne 404 si l'élève n'existe pas dans l'établissement courant. Requiert la permission "eleve.changer_statut".</summary>
    /// <param name="id">Identifiant de l'élève dont le statut doit être modifié.</param>
    /// <param name="requete">Les données du nouveau statut.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Pas de contenu en cas de succès.</returns>
    [HttpPost("{id:guid}/changer-statut")]
    [RequierPermission("eleve.changer_statut")]
    public async Task<IActionResult> ChangerStatut(Guid id, ChangerStatutEleveRequeteApi requete, CancellationToken ct)
    {
        var commande = new ChangerStatutEleveCommand(_utilisateurCourant.EtablissementId!.Value, id, requete.NouveauStatutId, _utilisateurCourant.UtilisateurId!.Value);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Récupère l'historique des changements de statut d'un élève. Retourne 404 si l'élève n'existe pas dans l'établissement courant. Requiert la permission "historique_statut_eleve.consulter".</summary>
    /// <param name="id">Identifiant de l'élève dont il faut consulter l'historique.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des changements de statut historisés.</returns>
    [HttpGet("{id:guid}/historique-statut")]
    [RequierPermission("historique_statut_eleve.consulter")]
    public async Task<ActionResult<IReadOnlyList<HistoriqueStatutEleveDto>>> ObtenirHistoriqueStatut(Guid id, CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirHistoriqueStatutEleveQuery(_utilisateurCourant.EtablissementId!.Value, id), ct);
        return Ok(resultat);
    }
}

/// <summary>Corps de la requête pour créer un élève.</summary>
/// <param name="NumeroMatricule">Numéro matricule unique de l'élève.</param>
/// <param name="Prenom">Prénom de l'élève.</param>
/// <param name="Nom">Nom de famille de l'élève.</param>
/// <param name="DateNaissance">Date de naissance de l'élève.</param>
/// <param name="StatutEleveId">Identifiant du statut initial de l'élève.</param>
/// <param name="Sexe">Sexe de l'élève (optionnel).</param>
/// <param name="LieuNaissance">Lieu de naissance de l'élève (optionnel).</param>
/// <param name="EtablissementPrecedent">Établissement fréquenté avant celui-ci (optionnel).</param>
/// <param name="PhotoNomFichier">Nom du fichier photo déjà déposé localement par le client (optionnel) — jamais un chemin complet, voir IServicePhotoEleve côté client.</param>
/// <param name="Adresse">Adresse de résidence de l'élève, texte libre de 250 caractères au plus (optionnel).</param>
public sealed record CreerEleveRequeteApi(
    string? NumeroMatricule, string Prenom, string Nom, DateTime DateNaissance, Guid StatutEleveId, string? Sexe,
    string? LieuNaissance = null, string? EtablissementPrecedent = null, string? PhotoNomFichier = null, string? Adresse = null);

/// <summary>Corps de la requête pour modifier l'identité d'un élève.</summary>
/// <param name="Prenom">Prénom de l'élève.</param>
/// <param name="Nom">Nom de famille de l'élève.</param>
/// <param name="DateNaissance">Date de naissance de l'élève.</param>
/// <param name="Sexe">Sexe de l'élève (optionnel).</param>
/// <param name="LieuNaissance">Lieu de naissance de l'élève (optionnel).</param>
/// <param name="EtablissementPrecedent">Établissement fréquenté avant celui-ci (optionnel).</param>
/// <param name="PhotoNomFichier">Nom du fichier photo déjà déposé localement par le client (optionnel).</param>
/// <param name="Adresse">Adresse de résidence de l'élève, texte libre de 250 caractères au plus (optionnel).</param>
public sealed record ModifierEleveRequeteApi(
    string Prenom, string Nom, DateTime DateNaissance, string? Sexe,
    string? LieuNaissance = null, string? EtablissementPrecedent = null, string? PhotoNomFichier = null, string? Adresse = null);

/// <summary>Corps de la requête pour changer le statut d'un élève.</summary>
/// <param name="NouveauStatutId">Identifiant du nouveau statut de l'élève.</param>
public sealed record ChangerStatutEleveRequeteApi(Guid NouveauStatutId);
