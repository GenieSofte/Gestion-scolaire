using GenieSoft.Api.Controllers;
using Xunit;

namespace GenieSoft.Api.Tests;

/// <summary>Audit Z6 : une clé par capacité, la clé commune ne sert que de repli.</summary>
public sealed class DashboardEtablissementsOptionsTests
{
    [Fact]
    public void La_cle_d_une_capacite_n_ouvre_pas_les_autres()
    {
        var options = new DashboardEtablissementsOptions
        {
            CleSecrete = "commune",
            CleSuspension = "cle-suspension",
            CleReferentielPays = "cle-pays",
            CleRecuperation = "cle-recuperation",
        };

        Assert.True(options.CleValide(CapaciteDashboard.Suspension, "cle-suspension"));
        Assert.False(options.CleValide(CapaciteDashboard.Recuperation, "cle-suspension"));
        Assert.False(options.CleValide(CapaciteDashboard.ReferentielPays, "cle-suspension"));
        Assert.False(options.CleValide(CapaciteDashboard.Suspension, "commune"));
    }

    [Fact]
    public void Sans_cle_dediee_la_cle_commune_sert_de_repli()
    {
        var options = new DashboardEtablissementsOptions { CleSecrete = "commune", CleRecuperation = "cle-recuperation" };

        Assert.True(options.CleValide(CapaciteDashboard.Suspension, "commune"));
        Assert.False(options.CleValide(CapaciteDashboard.Recuperation, "commune"));
    }

    [Fact]
    public void Sans_aucune_cle_tout_est_refuse()
    {
        var options = new DashboardEtablissementsOptions();

        Assert.False(options.CleValide(CapaciteDashboard.Suspension, ""));
        Assert.False(options.CleValide(CapaciteDashboard.Suspension, null));
    }
}
