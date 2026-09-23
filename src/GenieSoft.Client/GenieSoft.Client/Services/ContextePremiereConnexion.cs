using System;

namespace GenieSoft.Client.Services;

/// <summary>Transmet le mot de passe qui vient de servir à la connexion à
/// la prochaine construction de PremiereConnexionViewModel, quand
/// SessionUtilisateur.DoitChangerMotDePasse impose ce détour avant le
/// tableau de bord — même patron que les autres Contexte*, lu une seule
/// fois puis remis à null. Ne survit jamais plus longtemps que la
/// transition d'écran qui suit une connexion réussie.</summary>
public static class ContextePremiereConnexion
{
    public static string? MotDePasseActuel { get; set; }
}
