namespace GenieSoft.Client.Services;

/// <summary>Transmet l'onglet sur lequel ParametresViewModel doit s'ouvrir à
/// la prochaine construction — même patron que ContextePremiereConnexion,
/// lu une seule fois puis remis à null. Posé par "Mon profil" (badge du pied
/// de sidebar, Controls/AppShell) juste avant de naviguer vers "parametres",
/// pour arriver directement sur l'onglet "Compte et sécurité" plutôt que sur
/// le premier onglet.</summary>
public static class ContexteParametres
{
    public static string? OngletInitial { get; set; }
}
