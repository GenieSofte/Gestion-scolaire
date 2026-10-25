using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Auth;

/// <summary>Où va l'utilisateur une fois connecté (et son mot de passe personnel défini) : les conditions d'utilisation d'abord,
/// tant que la version en vigueur n'est pas acceptée.</summary>
public static class AiguillageApresConnexion
{
    public const string CleConditions = "conditions-utilisation";
    public const string CleTableauDeBord = "tableau-de-bord";

    /// <summary>Si la vérification elle-même échoue (base du poste illisible), les conditions sont demandées quand même : mieux vaut
    /// les présenter une fois de trop que laisser entrer sans acceptation.</summary>
    public static async Task<string> CleEcranAsync(IServiceConditionsUtilisation conditions)
    {
        try
        {
            return await conditions.DoitAccepterAsync(CancellationToken.None) ? CleConditions : CleTableauDeBord;
        }
        catch (Exception)
        {
            return CleConditions;
        }
    }
}
