using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceSynchronisationArrierePlanTests
{
    /// <summary>Vérifie que Demarrer()/Arreter() ne lèvent aucune exception
    /// et peuvent s'enchaîner sans laisser de tâche en cours — le service
    /// doit pouvoir démarrer et s'arrêter proprement même si aucune session
    /// n'est en cache (pas de jeton, donc rien à synchroniser), ce qui est
    /// le cas par défaut dans un environnement de test qui n'a pas
    /// configuré ConfigurationClient.</summary>
    [Fact]
    public void Demarrer_puis_Arreter_ne_leve_aucune_exception()
    {
        var service = new ServiceSynchronisationArrierePlan(intervalle: TimeSpan.FromMilliseconds(50));

        service.Demarrer();
        service.Arreter();
    }

    [Fact]
    public void Arreter_est_sans_effet_si_Demarrer_n_a_jamais_ete_appele()
    {
        var service = new ServiceSynchronisationArrierePlan(intervalle: TimeSpan.FromMilliseconds(50));

        service.Arreter();
    }

    [Fact]
    public void Demarrer_est_reentrant_sans_dupliquer_le_cycle()
    {
        var service = new ServiceSynchronisationArrierePlan(intervalle: TimeSpan.FromMilliseconds(50));

        service.Demarrer();
        service.Demarrer();
        service.Arreter();
    }

    [Fact]
    public async Task Cycle_sans_session_en_cache_ne_modifie_pas_EtatSynchronisation()
    {
        EtatSynchronisation.Reinitialiser();
        var service = new ServiceSynchronisationArrierePlan(intervalle: TimeSpan.FromMilliseconds(20));

        try
        {
            service.Demarrer();
            await Task.Delay(100);
            service.Arreter();

            Assert.Null(EtatSynchronisation.DernierCycleReussi);
            // 2026-10-10 : DerniereErreur/DerniereErreurEstSessionExpiree ne doivent
            // jamais se déclencher pour "jamais connecté" — distinct du cas "session
            // expirée" (voir le commentaire de tête d'ExecuterUnCycleAsync), qui lui
            // seul pose désormais un message et le drapeau.
            Assert.Null(service.DerniereErreur);
            Assert.False(service.DerniereErreurEstSessionExpiree);
        }
        finally
        {
            EtatSynchronisation.Reinitialiser();
        }
    }

    /// <summary>"Synchroniser maintenant" du pied de sidebar (RAPPORT.md
    /// §78) : déclenche un cycle sans attendre Demarrer()/le prochain tour
    /// de la boucle automatique.</summary>
    [Fact]
    public async Task SynchroniserMaintenantAsync_execute_un_cycle_sans_Demarrer()
    {
        EtatSynchronisation.Reinitialiser();
        var service = new ServiceSynchronisationArrierePlan(intervalle: TimeSpan.FromMinutes(5));

        try
        {
            await service.SynchroniserMaintenantAsync(CancellationToken.None);

            // Pas de session en cache dans cet environnement de test (voir
            // Cycle_sans_session_en_cache_ne_modifie_pas_EtatSynchronisation) :
            // le cycle revient tôt, sans toucher DernierCycleReussi — mais
            // doit laisser EstEnCours à faux (filet de sécurité TerminerCycle).
            Assert.Null(EtatSynchronisation.DernierCycleReussi);
            Assert.False(EtatSynchronisation.EstEnCours);
        }
        finally
        {
            EtatSynchronisation.Reinitialiser();
        }
    }

    /// <summary>Le verrou interne du cycle (SemaphoreSlim) ne doit jamais
    /// bloquer indéfiniment deux appels successifs — même sans session en
    /// cache, où chaque cycle revient très vite.</summary>
    [Fact]
    public async Task SynchroniserMaintenantAsync_peut_etre_appele_plusieurs_fois_de_suite()
    {
        EtatSynchronisation.Reinitialiser();
        var service = new ServiceSynchronisationArrierePlan(intervalle: TimeSpan.FromMinutes(5));

        try
        {
            await service.SynchroniserMaintenantAsync(CancellationToken.None);
            await service.SynchroniserMaintenantAsync(CancellationToken.None);

            Assert.False(EtatSynchronisation.EstEnCours);
        }
        finally
        {
            EtatSynchronisation.Reinitialiser();
        }
    }

    // La synchronisation ne part qu'avec le jeton de la personne connectée (2026-10-27) : après une connexion hors ligne, le jeton gardé
    // sur le poste pouvait être celui du compte précédent, et les changements partaient sous son identité.

    [Fact]
    public void Le_jeton_de_la_personne_connectee_sert_a_synchroniser()
    {
        var id = Guid.NewGuid();

        Assert.True(ServiceSynchronisationArrierePlan.JetonAppartientAuConnecte(id, id));
    }

    [Fact]
    public void Le_jeton_d_un_autre_compte_ne_sert_pas()
    {
        Assert.False(ServiceSynchronisationArrierePlan.JetonAppartientAuConnecte(Guid.NewGuid(), Guid.NewGuid()));
    }

    [Fact]
    public void Sans_personne_connectee_aucun_jeton_ne_sert()
    {
        Assert.False(ServiceSynchronisationArrierePlan.JetonAppartientAuConnecte(Guid.NewGuid(), null));
    }

    /// <summary>Travail 10e : un refus du serveur (trop de demandes, envoi trop gros, réseau coupé) donne une phrase claire, jamais le texte technique.</summary>
    [Theory]
    [InlineData(System.Net.HttpStatusCode.TooManyRequests, "beaucoup de demandes")]
    [InlineData(System.Net.HttpStatusCode.RequestEntityTooLarge, "trop volumineux")]
    [InlineData(null, "Réseau ou serveur indisponible")]
    [InlineData(System.Net.HttpStatusCode.InternalServerError, "reprendra seule")]
    public void Travail10_un_echec_reseau_donne_un_message_clair(System.Net.HttpStatusCode? statut, string attendu)
    {
        var message = ServiceSynchronisationArrierePlan.MessageEchecReseau(statut);

        Assert.Contains(attendu, message);
        Assert.Contains("saisies sont conservées", message);
        Assert.DoesNotContain("status code", message, StringComparison.OrdinalIgnoreCase);
    }
}
