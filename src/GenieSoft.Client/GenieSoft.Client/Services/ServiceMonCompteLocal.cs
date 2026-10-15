using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'<see cref="IServiceMonCompte"/> (RAPPORT.md §102, lot 1A).</summary>
public sealed class ServiceMonCompteLocal : IServiceMonCompte
{
    public async Task<ProfilCompte?> ObtenirAsync(CancellationToken ct)
    {
        if (SessionUtilisateur.UtilisateurId is not { } utilisateurId)
        {
            return null;
        }

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();

        var utilisateur = await new LocalUtilisateurRepository(contexte).ObtenirParIdAsync(utilisateurId, etablissementId, ct);
        if (utilisateur is null)
        {
            return null;
        }

        var roles = await new LocalUtilisateurRoleRepository(contexte).ObtenirParUtilisateurAsync(utilisateurId, ct);
        var rolePrincipal = roles.FirstOrDefault(r => r.RolePrincipal) ?? roles.FirstOrDefault();
        var role = rolePrincipal is null ? null : await new LocalRoleRepository(contexte).ObtenirParIdAsync(rolePrincipal.RoleId, ct);
        var etablissement = await new LocalEtablissementRepository(contexte).ObtenirParIdAsync(etablissementId, ct);

        return new ProfilCompte(utilisateur.Id, utilisateur.NomComplet, utilisateur.NomUtilisateur, role?.Nom, etablissement?.Nom, utilisateur.DerniereConnexion);
    }
}
