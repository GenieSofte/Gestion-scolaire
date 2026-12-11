using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Etablissements.Commands.ModifierIdentiteEtablissement;
using GenieSoft.Application.Etablissements.Commands.ModifierParametresAcademiquesEtablissement;
using GenieSoft.Application.Etablissements.Queries.ObtenirEtablissement;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère l'identité de l'établissement courant.</summary>
[ApiController]
[Route("api/etablissement")]
public sealed class EtablissementController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="EtablissementController"/>.</summary>
    public EtablissementController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Renvoie l'identité de l'établissement courant. Requiert la permission "etablissement.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'établissement courant.</returns>
    [HttpGet]
    [RequierPermission("etablissement.consulter")]
    public async Task<ActionResult<EtablissementDto>> Obtenir(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirEtablissementQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Travail 13c : espace occupé par les documents de l'école et son quota (jauge des Paramètres).</summary>
    [HttpGet("stockage")]
    [RequierPermission("etablissement.consulter")]
    public async Task<ActionResult<EspaceStockageDto>> Stockage(
        [FromServices] GenieSoft.Domain.Interfaces.IDocumentEnseignantRepository documents, CancellationToken ct) =>
        Ok(new EspaceStockageDto(await documents.TailleTotaleAsync(_utilisateurCourant.EtablissementId!.Value, ct),
            GenieSoft.Domain.Regles.ReglesDocumentEnseignant.QuotaParEcoleOctets));

    /// <summary>Modifie l'identité de l'établissement courant (le secteur n'est pas modifiable). Requiert la permission "etablissement.modifier".</summary>
    /// <param name="requete">Les nouvelles données d'identité.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPut("identite")]
    [RequierPermission("etablissement.modifier")]
    public async Task<IActionResult> ModifierIdentite(ModifierIdentiteEtablissementRequeteApi requete, CancellationToken ct)
    {
        var commande = new ModifierIdentiteEtablissementCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.Nom, requete.Ville, requete.Region, requete.Telephone,
            requete.Email, requete.LogoUrl, requete.NomSignataire, requete.FonctionSignataire, requete.NumeroAgrement,
            requete.Mentions, requete.CouleurCarte, requete.LogoCarteEnTete);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }

    /// <summary>Modifie les paramètres académiques de l'établissement courant (seuil de passage, délai de justification, capacité de classe, blocage du bulletin, mode de génération du matricule, note de conduite par défaut, vide = aucune). Requiert la permission "etablissement.modifier".</summary>
    /// <param name="requete">Les nouveaux paramètres académiques.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    [HttpPut("parametres-academiques")]
    [RequierPermission("etablissement.modifier")]
    public async Task<IActionResult> ModifierParametresAcademiques(ModifierParametresAcademiquesEtablissementRequeteApi requete, CancellationToken ct)
    {
        var commande = new ModifierParametresAcademiquesEtablissementCommand(
            _utilisateurCourant.EtablissementId!.Value, requete.SeuilMoyennePassage, requete.DelaiJustificationAbsenceJours,
            requete.CapaciteMaxClasse, requete.BlocageBulletinSiImpaye, requete.GenerationMatriculeAutomatique, requete.NoteConduiteParDefaut,
            requete.CoefficientConduite);
        await _mediateur.Send(commande, ct);
        return NoContent();
    }
}

/// <summary>Corps de la requête pour modifier l'identité de l'établissement. Sans <paramref name="Mentions"/>, les mentions
/// officielles restent inchangées ; sans <paramref name="CouleurCarte"/>, la couleur de la carte scolaire aussi.</summary>
public sealed record ModifierIdentiteEtablissementRequeteApi(
    string Nom, string? Ville, string? Region, string? Telephone, string? Email,
    string? LogoUrl, string? NomSignataire, string? FonctionSignataire, string? NumeroAgrement,
    MentionsOfficiellesEtablissement? Mentions = null, string? CouleurCarte = null, bool? LogoCarteEnTete = null);

/// <summary>Corps de la requête pour modifier les paramètres académiques de l'établissement.</summary>
public sealed record ModifierParametresAcademiquesEtablissementRequeteApi(
    decimal SeuilMoyennePassage, int DelaiJustificationAbsenceJours, int CapaciteMaxClasse,
    bool BlocageBulletinSiImpaye, bool GenerationMatriculeAutomatique, decimal? NoteConduiteParDefaut = null,
    decimal? CoefficientConduite = null);

/// <summary>Octets utilisés et quota de l'école.</summary>
public sealed record EspaceStockageDto(long Utilise, long Quota);
