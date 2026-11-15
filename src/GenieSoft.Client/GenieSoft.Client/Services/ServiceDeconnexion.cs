using System.Threading.Tasks;
using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.Services;

/// <summary>Déconnexion de ce poste (RAPPORT.md §102, lot 1A) : le pied de la barre latérale ET l'onglet « Compte et sécurité » la proposent, ils partagent donc UNE seule
/// définition — la confirmation, puis un nettoyage 100 % local (jamais d'appel réseau : le jeton expire de lui-même côté serveur, rien à révoquer ici), donc une
/// déconnexion reste possible sans réseau.</summary>
public static class ServiceDeconnexion
{
    /// <summary>Demande confirmation puis nettoie la session. Retourne vrai si l'utilisateur a confirmé (l'appelant navigue alors vers l'écran de connexion).</summary>
    public static Task<bool> DemanderAsync(IServiceModal? modal = null)
    {
        var service = modal ?? ServiceModal.Instance;
        // Le bouton reste cliquable derrière une modal non bloquante (guide d'utilisation) : on la ferme, sinon la confirmation plante l'application.
        service.FermerActive();
        return service.ConfirmerAsync(
            "Se déconnecter",
            "Vous allez être déconnecté de ce poste. Voulez-vous continuer ?",
            _ =>
            {
                Nettoyer();
                return Task.CompletedTask;
            },
            texteConfirmer: "Se déconnecter",
            destructif: true);
    }

    /// <summary>Arrête la synchronisation, efface le jeton gardé pour elle, la session mémorisée sur le disque puis la session en mémoire. Sans confirmation.</summary>
    public static void Nettoyer()
    {
        try
        {
            var synchronisation = ConteneurApplication.Fournisseur.GetRequiredService<ServiceSynchronisationArrierePlan>();
            synchronisation.Arreter();
        }
        catch
        {
            // DI parfois indisponible (galerie de démonstration) : la déconnexion elle-même ne doit jamais en dépendre.
        }

        try
        {
            using var contexte = GenieSoft.Client.Data.GenieSoftLocalDbContext.OuvrirBaseParDefaut();
            new GenieSoft.Client.Data.GestionnaireSessionLocale(contexte).Effacer();
        }
        catch
        {
            // Base locale indisponible : la synchronisation refuse de toute façon un jeton qui n'est pas celui de la personne connectée.
        }

        new ServiceSessionPersistante().Effacer();
        SessionUtilisateur.Fermer();
    }
}
