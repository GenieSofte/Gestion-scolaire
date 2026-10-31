using DashboardControle.Web.Services;
using Xunit;

namespace DashboardControle.Web.Tests;

/// <summary>AUDIT Z1 : une étape intermédiaire épuisée ne se rejoue pas, et les échecs cumulés verrouillent le compte opérateur.</summary>
public class RegistreDoubleAuthentificationTests
{
    private static readonly DateTimeOffset Debut = new(2026, 10, 31, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Une_etape_brulee_reste_refusee_jusqu_a_son_expiration()
    {
        var registre = new RegistreDoubleAuthentification();
        registre.Bruler("etape", Debut);

        Assert.True(registre.EstBrulee("etape", Debut.AddMinutes(4)));
        Assert.False(registre.EstBrulee("etape", Debut + DoubleAuthentification.DureeEtapeDeux));
        Assert.False(registre.EstBrulee("autre", Debut));
    }

    [Fact]
    public void Les_echecs_cumules_verrouillent_puis_le_verrou_expire()
    {
        var registre = new RegistreDoubleAuthentification();
        for (var i = 0; i < DoubleAuthentification.EchecsGlobauxMax - 1; i++) registre.EnregistrerEchecGlobal(Debut);
        Assert.False(registre.EstVerrouilleGlobalement(Debut));

        registre.EnregistrerEchecGlobal(Debut);
        Assert.True(registre.EstVerrouilleGlobalement(Debut.AddMinutes(14)));
        Assert.False(registre.EstVerrouilleGlobalement(Debut + DoubleAuthentification.DureeVerrouGlobal));

        // Après expiration, le compteur repart de zéro : un seul échec ne reverrouille pas.
        registre.EnregistrerEchecGlobal(Debut.AddMinutes(20));
        Assert.False(registre.EstVerrouilleGlobalement(Debut.AddMinutes(20)));
    }

    [Fact]
    public void Une_connexion_reussie_remet_les_echecs_a_zero()
    {
        var registre = new RegistreDoubleAuthentification();
        for (var i = 0; i < DoubleAuthentification.EchecsGlobauxMax; i++) registre.EnregistrerEchecGlobal(Debut);

        registre.ReinitialiserEchecsGlobaux();

        Assert.False(registre.EstVerrouilleGlobalement(Debut));
    }
}
