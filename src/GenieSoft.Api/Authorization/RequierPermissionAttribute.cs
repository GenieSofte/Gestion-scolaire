using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GenieSoft.Api.Authorization;

/// <summary>Exige que l'utilisateur authentifié possède la permission indiquée (ex. "eleve.creer") pour accéder à l'action ou au contrôleur.</summary>
public sealed class RequierPermissionAttribute : AuthorizeAttribute, IAuthorizationFilter
{
    private readonly string _permissionRequise;

    /// <summary>Initialise une nouvelle instance de <see cref="RequierPermissionAttribute"/>.</summary>
    /// <param name="permissionRequise">Code de la permission requise (format "module.action").</param>
    public RequierPermissionAttribute(string permissionRequise) => _permissionRequise = permissionRequise;

    /// <summary>Vérifie que l'utilisateur est authentifié et possède la permission requise ; renvoie 401 ou 403 sinon.</summary>
    /// <param name="context">Le contexte du filtre d'autorisation.</param>
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (!(context.HttpContext.User.Identity?.IsAuthenticated ?? false))
        {
            context.Result = new Microsoft.AspNetCore.Mvc.UnauthorizedResult();
            return;
        }

        var possedeLaPermission = context.HttpContext.User
            .FindAll("permission")
            .Any(c => c.Value == _permissionRequise);

        if (!possedeLaPermission)
        {
            context.Result = new Microsoft.AspNetCore.Mvc.ForbidResult();
        }
    }
}
