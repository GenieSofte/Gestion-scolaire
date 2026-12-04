using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Enseignants;
using GenieSoft.Application.Enseignants.Commands.ChangerStatutActifEnseignant;
using GenieSoft.Application.Enseignants.Commands.CreerEnseignant;
using GenieSoft.Application.Enseignants.Commands.ModifierEnseignant;
using GenieSoft.Application.Enseignants.Queries.ObtenirEnseignants;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les enseignants et leur information (profil, qualifications, spécialités).</summary>
[ApiController]
[Route("api/enseignants")]
public sealed class EnseignantsController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="EnseignantsController"/>.</summary>
    public EnseignantsController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les enseignants de l'établissement courant. Requiert la permission "enseignant.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des enseignants correspondants.</returns>
    [HttpGet]
    [RequierPermission("enseignant.consulter")]
    public async Task<ActionResult<IReadOnlyList<EnseignantDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirEnseignantsQuery(
            _utilisateurCourant.EtablissementId!.Value, AccesNumeroCarteIdentite.Autorise(_utilisateurCourant.Permissions)), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre un nouvel enseignant dans l'établissement courant. Requiert la permission "enseignant.creer".</summary>
    /// <param name="requete">Les données de l'enseignant à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'enseignant créé.</returns>
    [HttpPost]
    [RequierPermission("enseignant.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerEnseignantRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerEnseignantCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.Prenom, requete.Nom, requete.StatutEnseignantId,
            requete.CodeEnseignant, requete.Sexe, requete.Telephone, requete.Qualification, requete.Specialite,
            requete.Email, requete.MatiereIds, requete.NumeroCarteIdentite, requete.AnneesExperience);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }

    /// <summary>Modifie le profil d'un enseignant existant (identité, contact, qualification, statut).
    /// Retourne 404 si l'enseignant n'existe pas dans l'établissement courant. Requiert la permission "enseignant.modifier".</summary>
    /// <param name="id">Identifiant de l'enseignant à modifier.</param>
    /// <param name="requete">Les données mises à jour de l'enseignant.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Pas de contenu en cas de succès.</returns>
    [HttpPut("{id:guid}")]
    [RequierPermission("enseignant.modifier")]
    public async Task<IActionResult> Modifier(Guid id, ModifierEnseignantRequeteApi requete, CancellationToken ct)
    {
        var commande = new ModifierEnseignantCommand(
            _utilisateurCourant.EtablissementId!.Value, id, requete.Prenom, requete.Nom, requete.StatutEnseignantId,
            requete.Sexe, requete.Telephone, requete.Qualification, requete.Specialite,
            requete.Email, requete.MatiereIds, requete.NumeroCarteIdentite, requete.AnneesExperience);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Active ou désactive un enseignant. Retourne 404 si l'enseignant n'existe pas dans
    /// l'établissement courant. Requiert la permission "enseignant.desactiver".</summary>
    /// <param name="id">Identifiant de l'enseignant.</param>
    /// <param name="requete">Le nouveau statut actif/inactif.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>Pas de contenu en cas de succès.</returns>
    [HttpPut("{id:guid}/statut")]
    [RequierPermission("enseignant.desactiver")]
    public async Task<IActionResult> ChangerStatut(Guid id, ChangerStatutActifEnseignantRequeteApi requete, CancellationToken ct)
    {
        var commande = new ChangerStatutActifEnseignantCommand(_utilisateurCourant.EtablissementId!.Value, id, requete.Actif);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour créer un enseignant.</summary>
/// <param name="Prenom">Prénom de l'enseignant.</param>
/// <param name="Nom">Nom de famille de l'enseignant.</param>
/// <param name="StatutEnseignantId">Identifiant du statut de l'enseignant.</param>
/// <param name="CodeEnseignant">Code d'identification unique de l'enseignant (optionnel).</param>
/// <param name="Sexe">Sexe de l'enseignant (optionnel).</param>
/// <param name="Telephone">Numéro de téléphone de l'enseignant (optionnel).</param>
/// <param name="Qualification">Qualification académique de l'enseignant (optionnelle).</param>
/// <param name="Specialite">Spécialité d'enseignement (optionnelle).</param>
/// <param name="Email">Adresse courriel (optionnelle).</param>
/// <param name="MatiereIds">Matières enseignées (optionnel).</param>
/// <param name="NumeroCarteIdentite">Numéro de la carte d'identité (optionnel).</param>
/// <param name="AnneesExperience">Années d'expérience (optionnel).</param>
public sealed record CreerEnseignantRequeteApi(
    string Prenom, string Nom, Guid StatutEnseignantId,
    string? CodeEnseignant, string? Sexe, string? Telephone, string? Qualification, string? Specialite,
    string? Email = null, IReadOnlyList<Guid>? MatiereIds = null, string? NumeroCarteIdentite = null, int? AnneesExperience = null);

/// <summary>Corps de la requête pour modifier un enseignant. MatiereIds à
/// <c>null</c> laisse les matières enseignées inchangées ; une liste non
/// nulle (même vide) les remplace intégralement.</summary>
public sealed record ModifierEnseignantRequeteApi(
    string Prenom, string Nom, Guid StatutEnseignantId, string? Sexe, string? Telephone, string? Qualification, string? Specialite,
    string? Email, IReadOnlyList<Guid>? MatiereIds, string? NumeroCarteIdentite = null, int? AnneesExperience = null);

/// <summary>Corps de la requête pour activer/désactiver un enseignant.</summary>
public sealed record ChangerStatutActifEnseignantRequeteApi(bool Actif);
