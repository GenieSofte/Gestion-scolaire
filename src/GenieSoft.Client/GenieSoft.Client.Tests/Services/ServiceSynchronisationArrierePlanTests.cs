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
        }
        finally
        {
            EtatSynchronisation.Reinitialiser();
        }
    }
}
