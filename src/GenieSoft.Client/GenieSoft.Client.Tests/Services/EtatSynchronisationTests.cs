using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

public class EtatSynchronisationTests
{
    [Fact]
    public void Etat_initial_est_jamais_synchronise()
    {
        EtatSynchronisation.Reinitialiser();

        Assert.Null(EtatSynchronisation.DernierCycleReussi);
        Assert.Null(EtatSynchronisation.DerniereSynchroReussieLe);
    }

    [Fact]
    public void EnregistrerReussite_pose_le_succes_et_lhorodatage()
    {
        EtatSynchronisation.Reinitialiser();
        var maintenant = new DateTime(2026, 9, 23, 10, 32, 0, DateTimeKind.Utc);

        EtatSynchronisation.EnregistrerReussite(maintenant);

        try
        {
            Assert.True(EtatSynchronisation.DernierCycleReussi);
            Assert.Equal(maintenant, EtatSynchronisation.DerniereSynchroReussieLe);
        }
        finally
        {
            EtatSynchronisation.Reinitialiser();
        }
    }

    [Fact]
    public void EnregistrerEchec_pose_lechec_sans_toucher_au_dernier_horodatage_reussi()
    {
        EtatSynchronisation.Reinitialiser();
        var dernierSucces = new DateTime(2026, 9, 23, 9, 0, 0, DateTimeKind.Utc);
        EtatSynchronisation.EnregistrerReussite(dernierSucces);

        EtatSynchronisation.EnregistrerEchec();

        try
        {
            Assert.False(EtatSynchronisation.DernierCycleReussi);
            Assert.Equal(dernierSucces, EtatSynchronisation.DerniereSynchroReussieLe);
        }
        finally
        {
            EtatSynchronisation.Reinitialiser();
        }
    }

    [Fact]
    public void EnregistrerReussite_leve_Changed()
    {
        EtatSynchronisation.Reinitialiser();
        var leve = false;
        EtatSynchronisation.Changed += (_, _) => leve = true;

        try
        {
            EtatSynchronisation.EnregistrerReussite(DateTime.UtcNow);
            Assert.True(leve);
        }
        finally
        {
            EtatSynchronisation.Reinitialiser();
        }
    }

    [Fact]
    public void EnregistrerEchec_leve_Changed()
    {
        EtatSynchronisation.Reinitialiser();
        var leve = false;
        EtatSynchronisation.Changed += (_, _) => leve = true;

        try
        {
            EtatSynchronisation.EnregistrerEchec();
            Assert.True(leve);
        }
        finally
        {
            EtatSynchronisation.Reinitialiser();
        }
    }

    /// <summary>RAPPORT.md §78 — l'indicateur du pied de sidebar doit pouvoir
    /// montrer un 3e état ("Synchronisation en cours…"), distinct de
    /// réussi/échoué.</summary>
    [Fact]
    public void DemarrerCycle_pose_EstEnCours_et_leve_Changed()
    {
        EtatSynchronisation.Reinitialiser();
        var leve = false;
        EtatSynchronisation.Changed += (_, _) => leve = true;

        try
        {
            EtatSynchronisation.DemarrerCycle();

            Assert.True(EtatSynchronisation.EstEnCours);
            Assert.True(leve);
        }
        finally
        {
            EtatSynchronisation.Reinitialiser();
        }
    }

    [Fact]
    public void EnregistrerReussite_leve_EstEnCours_a_faux()
    {
        EtatSynchronisation.Reinitialiser();
        EtatSynchronisation.DemarrerCycle();

        EtatSynchronisation.EnregistrerReussite(DateTime.UtcNow);

        try
        {
            Assert.False(EtatSynchronisation.EstEnCours);
        }
        finally
        {
            EtatSynchronisation.Reinitialiser();
        }
    }

    [Fact]
    public void EnregistrerEchec_leve_EstEnCours_a_faux()
    {
        EtatSynchronisation.Reinitialiser();
        EtatSynchronisation.DemarrerCycle();

        EtatSynchronisation.EnregistrerEchec();

        try
        {
            Assert.False(EtatSynchronisation.EstEnCours);
        }
        finally
        {
            EtatSynchronisation.Reinitialiser();
        }
    }

    /// <summary>Filet de sécurité pour le chemin "aucune session en cache"
    /// de ServiceSynchronisationArrierePlan, qui ne passe par ni
    /// EnregistrerReussite ni EnregistrerEchec.</summary>
    [Fact]
    public void TerminerCycle_leve_EstEnCours_a_faux_meme_sans_reussite_ni_echec()
    {
        EtatSynchronisation.Reinitialiser();
        EtatSynchronisation.DemarrerCycle();

        EtatSynchronisation.TerminerCycle();

        try
        {
            Assert.False(EtatSynchronisation.EstEnCours);
        }
        finally
        {
            EtatSynchronisation.Reinitialiser();
        }
    }

    [Fact]
    public void TerminerCycle_est_sans_effet_si_aucun_cycle_nest_en_cours()
    {
        EtatSynchronisation.Reinitialiser();
        var leve = false;
        EtatSynchronisation.Changed += (_, _) => leve = true;

        try
        {
            EtatSynchronisation.TerminerCycle();

            Assert.False(EtatSynchronisation.EstEnCours);
            Assert.False(leve);
        }
        finally
        {
            EtatSynchronisation.Reinitialiser();
        }
    }
}
