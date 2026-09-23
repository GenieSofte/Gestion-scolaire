using System;

namespace GenieSoft.Client.Services;

/// <summary>
/// État du dernier cycle de <see cref="ServiceSynchronisationArrierePlan"/> —
/// même patron statique que <see cref="SessionUtilisateur"/> : un seul état
/// partagé pour tout le processus client, lu par AppShell (recréé à chaque
/// navigation, voir son commentaire de tête) pour afficher un indicateur
/// honnête au pied de la sidebar. Ne stocke jamais le détail d'une exception
/// de cycle — seulement le binaire réussi/échoué, cohérent avec le choix déjà
/// fait de ne jamais remonter le détail technique d'un cycle de synchro.
/// </summary>
public static class EtatSynchronisation
{
    /// <summary>Null tant qu'aucun cycle n'a encore réussi ni échoué depuis le
    /// démarrage du processus (ex. tout premier lancement, avant le premier
    /// cycle immédiat de ServiceSynchronisationArrierePlan.Demarrer()).</summary>
    public static bool? DernierCycleReussi { get; private set; }

    /// <summary>Horodatage UTC du dernier cycle réussi — reste celui du
    /// dernier succès même après un échec ultérieur (pour afficher "Hors
    /// ligne" tout en sachant depuis quand des données ont pu partir).</summary>
    public static DateTime? DerniereSynchroReussieLe { get; private set; }

    /// <summary>Levé après chaque EnregistrerReussite/EnregistrerEchec —
    /// AppShell s'y abonne pour rafraîchir son indicateur sans attendre la
    /// prochaine navigation.</summary>
    public static event EventHandler? Changed;

    public static void EnregistrerReussite(DateTime maintenant)
    {
        DernierCycleReussi = true;
        DerniereSynchroReussieLe = maintenant;
        Changed?.Invoke(null, EventArgs.Empty);
    }

    public static void EnregistrerEchec()
    {
        DernierCycleReussi = false;
        Changed?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>Remet l'état à zéro — usage réservé aux tests (chaque test
    /// doit repartir de "jamais synchronisé", même rôle que
    /// SessionUtilisateur.Fermer()).</summary>
    public static void Reinitialiser()
    {
        DernierCycleReussi = null;
        DerniereSynchroReussieLe = null;
    }
}
