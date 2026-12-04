using System.IdentityModel.Tokens.Jwt;
using GenieSoft.Domain.Entities;
using GenieSoft.Infrastructure.Persistence;
using GenieSoft.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Api.Services;

/// <summary>Refuse un jeton encore dans sa durée de validité mais émis AVANT un changement ou une réinitialisation du mot de passe,
/// une désactivation ou un changement de rôle : sans cette vérification, un jeton volé restait utilisable jusqu'à 8 heures après que
/// la victime a changé son mot de passe. Refuse aussi tout jeton d'une école suspendue. Un jeton sans tampon (émis avant cette vérification) est refusé : une reconnexion suffit.</summary>
public static class ValidationTamponSecurite
{
    /// <summary>Rejette le jeton validé s'il est antérieur au dernier changement de sécurité du compte.</summary>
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
        var etat = await baseDeDonnees.Set<Utilisateur>()
            .AsNoTracking()
            .Where(u => u.Id == utilisateurId)
            .Select(u => new
            {
                u.TamponSecurite,
                // AUDIT Z7 : la suspension d'une école ne valait qu'à la connexion ; ses jetons déjà émis restaient valables jusqu'à 8 heures.
                EcoleSuspendue = baseDeDonnees.Set<Etablissement>().Any(e => e.Id == u.EtablissementId && e.EstSuspendu),
            })
            .SingleOrDefaultAsync(contexte.HttpContext.RequestAborted);

        if (etat is null || etat.TamponSecurite != tamponJeton)
        {
            contexte.Fail("Jeton révoqué.");
        }
        else if (etat.EcoleSuspendue)
        {
            contexte.Fail("Établissement suspendu.");
        }
    }
}
