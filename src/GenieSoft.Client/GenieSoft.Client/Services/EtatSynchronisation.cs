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

    /// <summary>Un cycle (automatique ou déclenché manuellement depuis le
    /// pied de sidebar) est en train de s'exécuter — RAPPORT.md §78. Jamais
    /// vrai en même temps pour deux cycles : <see cref="ServiceSynchronisationArrierePlan"/>
    /// protège son unique cycle par un verrou (voir sa doc de classe).</summary>
    public static bool EstEnCours { get; private set; }

    /// <summary>Levé après chaque DemarrerCycle/EnregistrerReussite/EnregistrerEchec —
    /// AppShell s'y abonne pour rafraîchir son indicateur sans attendre la
    /// prochaine navigation.</summary>
    public static event EventHandler? Changed;

    public static void DemarrerCycle()
    {
        EstEnCours = true;
        Changed?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>Filet de sécurité appelé à la fin de CHAQUE cycle (voir
    /// <see cref="ServiceSynchronisationArrierePlan"/>), même sur un chemin
    /// qui ne passe par ni EnregistrerReussite ni EnregistrerEchec (ex.
    /// aucune session en cache) — sans lui, EstEnCours resterait bloqué à
    /// vrai indéfiniment sur ce chemin. Idempotent : sans effet visible si
    /// EnregistrerReussite/EnregistrerEchec a déjà tourné EstEnCours à faux,
    /// sinon il lève quand même Changed pour que l'indicateur sorte de son
    /// état "en cours".</summary>
    public static void TerminerCycle()
    {
        if (!EstEnCours) return;
        EstEnCours = false;
        Changed?.Invoke(null, EventArgs.Empty);
    }

    public static void EnregistrerReussite(DateTime maintenant)
    {
        DerniereSynchroReussieLe = maintenant;
        CauseDernierEchec = null;
        DernierCycleReussi = true;
        EstEnCours = false;
        Changed?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>Travail 17d : pourquoi le dernier cycle a échoué (null après une réussite ou avant tout cycle).</summary>
    public static CauseEchecSynchro? CauseDernierEchec { get; private set; }

    public static void EnregistrerEchec(CauseEchecSynchro cause = CauseEchecSynchro.Autre)
    {
        CauseDernierEchec = cause;
        DernierCycleReussi = false;
        EstEnCours = false;
        Changed?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>Remet l'état à zéro — usage réservé aux tests (chaque test
    /// doit repartir de "jamais synchronisé", même rôle que
    /// SessionUtilisateur.Fermer()).</summary>
    public static void Reinitialiser()
    {
        DernierCycleReussi = null;
        DerniereSynchroReussieLe = null;
        CauseDernierEchec = null;
        EstEnCours = false;
    }
}

/// <summary>Travail 17d : la cause d'un échec, pour ne jamais confondre « hors ligne » (normal) et « refusé » (à traiter).</summary>
public enum CauseEchecSynchro
{
    /// <summary>Réseau coupé, serveur injoignable ou momentanément indisponible : les saisies partiront seules.</summary>
    HorsLigne,
    /// <summary>Session expirée ou jeton d'un autre compte : il faut se reconnecter en ligne.</summary>
    Session,
    /// <summary>Le serveur exige une version plus récente du logiciel.</summary>
    PosteTropAncien,
    /// <summary>Le serveur a répondu mais refuse l'envoi.</summary>
    Refus,
    /// <summary>Toute autre cause.</summary>
    Autre,
}
