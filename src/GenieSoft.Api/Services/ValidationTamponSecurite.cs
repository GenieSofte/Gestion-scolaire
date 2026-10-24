using System.IdentityModel.Tokens.Jwt;
using GenieSoft.Domain.Entities;
using GenieSoft.Infrastructure.Persistence;
using GenieSoft.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Api.Services;

/// <summary>Refuse un jeton encore dans sa durée de validité mais émis AVANT un changement ou une réinitialisation du mot de passe,
/// une désactivation ou un changement de rôle : sans cette vérification, un jeton volé restait utilisable jusqu'à 8 heures après que
/// la victime a changé son mot de passe. Un jeton sans tampon (émis avant cette vérification) est refusé : une reconnexion suffit.</summary>
public static class ValidationTamponSecurite
{
    public static async Task VerifierAsync(TokenValidatedContext contexte)
    {
        var sujet = contexte.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        var tampon = contexte.Principal?.FindFirst(RevendicationsJeton.TamponSecurite)?.Value;
        if (!Guid.TryParse(sujet, out var utilisateurId) || !Guid.TryParse(tampon, out var tamponJeton))
        {
            contexte.Fail("Jeton sans tampon de sécurité.");
            return;
        }

        var baseDeDonnees = contexte.HttpContext.RequestServices.GetRequiredService<GenieSoftDbContext>();
        var tamponActuel = await baseDeDonnees.Set<Utilisateur>()
            .AsNoTracking()
            .Where(u => u.Id == utilisateurId)
            .Select(u => (Guid?)u.TamponSecurite)
            .SingleOrDefaultAsync(contexte.HttpContext.RequestAborted);

        if (tamponActuel != tamponJeton)
        {
            contexte.Fail("Jeton révoqué.");
        }
    }
}
