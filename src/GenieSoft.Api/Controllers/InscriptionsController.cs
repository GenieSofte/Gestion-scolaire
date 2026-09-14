using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Inscriptions.Commands.CreerInscription;
using GenieSoft.Application.Inscriptions.Queries.ObtenirInscriptions;
using GenieSoft.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Gère les inscriptions des élèves aux classes de l'établissement.</summary>
[ApiController]
[Route("api/inscriptions")]
public sealed class InscriptionsController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="InscriptionsController"/>.</summary>
    public InscriptionsController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les inscriptions de l'établissement courant. Requiert la permission "inscription.consulter".</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des inscriptions correspondantes.</returns>
    [HttpGet]
    [RequierPermission("inscription.consulter")]
    public async Task<ActionResult<IReadOnlyList<InscriptionDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirInscriptionsQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }

    /// <summary>Enregistre une nouvelle inscription d'un élève à une classe. Requiert la permission "inscription.creer".</summary>
    /// <param name="requete">Les données d'inscription à créer.</param>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>L'identifiant de l'inscription créée.</returns>
    [HttpPost]
    [RequierPermission("inscription.creer")]
    public async Task<ActionResult<Guid>> Creer(CreerInscriptionRequeteApi requete, CancellationToken ct)
    {
        var commande = new CreerInscriptionCommand(_utilisateurCourant.EtablissementId!.Value, requete.EleveId,
            requete.AnneeScolaireId, requete.ClasseId, requete.TypeInscription);
        var id = await _mediateur.Send(commande, ct);
        return CreatedAtAction(nameof(ObtenirListe), new { id }, id);
    }
}

/// <summary>Corps de la requête pour créer une nouvelle inscription.</summary>
/// <param name="EleveId">Identifiant de l'élève à inscrire.</param>
/// <param name="AnneeScolaireId">Identifiant de l'année scolaire concernée.</param>
/// <param name="ClasseId">Identifiant de la classe de destination.</param>
/// <param name="TypeInscription">Type d'inscription (ex. "nouveau", "transfert", "réinscription").</param>
public sealed record CreerInscriptionRequeteApi(Guid EleveId, Guid AnneeScolaireId, Guid ClasseId, TypeInscription TypeInscription);
