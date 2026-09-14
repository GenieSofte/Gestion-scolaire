using GenieSoft.Application.Common.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace GenieSoft.Api.Services;

/// <summary>Expose l'identité et les droits de l'utilisateur courant, extraits des claims du jeton JWT de la requête HTTP en cours.</summary>
public sealed class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _accesseurContexte;

    /// <summary>Initialise une nouvelle instance de <see cref="CurrentUserService"/>.</summary>
    public CurrentUserService(IHttpContextAccessor accesseurContexte) => _accesseurContexte = accesseurContexte;

    /// <summary>Identifiant de l'utilisateur authentifié (claim "sub"), ou <c>null</c> si absent/non authentifié.</summary>
    public Guid? UtilisateurId
    {
        get
        {
            var valeur = _accesseurContexte.HttpContext?.User.FindFirstValue(JwtRegisteredClaimNames.Sub);
            return Guid.TryParse(valeur, out var id) ? id : null;
        }
    }

    /// <summary>Identifiant de l'établissement de l'utilisateur authentifié (claim "etablissement_id"), source unique de vérité pour l'isolation multi-tenant.</summary>
    public Guid? EtablissementId
    {
        get
        {
            var valeur = _accesseurContexte.HttpContext?.User.FindFirstValue("etablissement_id");
            return Guid.TryParse(valeur, out var id) ? id : null;
        }
    }

    /// <summary>Liste des codes de permission (claims "permission") accordés à l'utilisateur authentifié.</summary>
    public IReadOnlyList<string> Permissions =>
        _accesseurContexte.HttpContext?.User.FindAll("permission").Select(c => c.Value).ToList()
        ?? new List<string>();
}
