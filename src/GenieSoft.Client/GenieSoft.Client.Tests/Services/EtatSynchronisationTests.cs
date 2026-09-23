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
}
