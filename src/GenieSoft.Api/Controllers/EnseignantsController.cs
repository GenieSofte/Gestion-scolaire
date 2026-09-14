using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Enseignants.Commands.CreerEnseignant;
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
        var resultat = await _mediateur.Send(new ObtenirEnseignantsQuery(_utilisateurCourant.EtablissementId!.Value), ct);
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
            requete.CodeEnseignant, requete.Sexe, requete.Telephone, requete.Qualification, requete.Specialite);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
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
public sealed record CreerEnseignantRequeteApi(
    string Prenom, string Nom, Guid StatutEnseignantId,
    string? CodeEnseignant, string? Sexe, string? Telephone, string? Qualification, string? Specialite);
