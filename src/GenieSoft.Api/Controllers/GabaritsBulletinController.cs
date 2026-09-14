using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.GabaritsBulletin.Commands.CreerGabaritBulletin;
using GenieSoft.Application.GabaritsBulletin.Queries.ObtenirGabaritsBulletin;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les gabarits de bulletin scolaire pour les classes de l'établissement.</summary>
[ApiController]
[Route("api/gabarits-bulletin")]
public sealed class GabaritsBulletinController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="GabaritsBulletinController"/>.</summary>
    public GabaritsBulletinController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les gabarits de bulletin de l'établissement courant. Requiert la permission "gabarit_bulletin.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des gabarits de bulletin correspondants.</returns>
    [HttpGet]
    [RequierPermission("gabarit_bulletin.consulter")]
    public async Task<ActionResult<IReadOnlyList<GabaritBulletinDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirGabaritsBulletinQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre un nouveau gabarit de bulletin. Requiert la permission "gabarit_bulletin.creer".</summary>
    /// <param name="requete">Les données du gabarit à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant du gabarit de bulletin créé.</returns>
    [HttpPost]
    [RequierPermission("gabarit_bulletin.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerGabaritBulletinRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerGabaritBulletinCommand(
            requete.Nom, requete.EnteteHtml, requete.PiedPageHtml, requete.ConfigurationMisePage, requete.ParDefaut,
            Systeme: false, _utilisateurCourant.EtablissementId!.Value, requete.ValidationAvantPublication);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer un nouveau gabarit de bulletin.</summary>
/// <param name="Nom">Nom du gabarit.</param>
/// <param name="EnteteHtml">Code HTML optionnel pour l'en-tête du bulletin.</param>
/// <param name="PiedPageHtml">Code HTML optionnel pour le pied de page du bulletin.</param>
/// <param name="ConfigurationMisePage">Configuration optionnelle de mise en page.</param>
/// <param name="ParDefaut">Indique si ce gabarit est défini par défaut.</param>
/// <param name="ValidationAvantPublication">Indique si une validation est requise avant la publication du bulletin.</param>
public sealed record CreerGabaritBulletinRequeteApi(
    string Nom, string? EnteteHtml, string? PiedPageHtml, string? ConfigurationMisePage, bool ParDefaut, bool ValidationAvantPublication);
