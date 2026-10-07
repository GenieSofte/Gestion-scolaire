using GenieSoft.Api.Authorization;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Roles.Queries.ObtenirRoles;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GenieSoft.Api.Controllers;

/// <summary>Expose les rôles attribuables aux utilisateurs de l'établissement (audit RBAC, 2026-10-07) :
/// les rôles système (Administrateur, Enseignant, Secrétariat, Comptable, Vie scolaire) et, le jour où
/// ce besoin apparaîtra, les rôles personnalisés propres à cet établissement.</summary>
[ApiController]
[Route("api/roles")]
public sealed class RolesController : ControllerBase
{
    private readonly ISender _mediateur;
    private readonly ICurrentUserService _utilisateurCourant;

    /// <summary>Initialise une nouvelle instance de <see cref="RolesController"/>.</summary>
    public RolesController(ISender mediateur, ICurrentUserService utilisateurCourant)
    {
        _mediateur = mediateur;
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Liste les rôles attribuables dans l'établissement courant. Nécessite la permission 'role.consulter'.</summary>
    /// <param name="ct">Jeton d'annulation.</param>
    /// <returns>La liste des rôles disponibles.</returns>
    [HttpGet]
    [RequierPermission("role.consulter")]
    public async Task<ActionResult<IReadOnlyList<RoleDto>>> ObtenirListe(CancellationToken ct)
    {
        var resultat = await _mediateur.Send(new ObtenirRolesQuery(_utilisateurCourant.EtablissementId!.Value), ct);
        return Ok(resultat);
    }
}
