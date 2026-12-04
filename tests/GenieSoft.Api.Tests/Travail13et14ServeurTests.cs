using GenieSoft.Api.Controllers;
using GenieSoft.Api.Services;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Xunit;

namespace GenieSoft.Api.Tests;

/// <summary>Travaux 13d (santé du disque) et 14b (version minimale des postes).</summary>
public class Travail13et14ServeurTests
{
    [Theory]
    [InlineData(100, 50, HealthStatus.Healthy)]
    [InlineData(100, 20, HealthStatus.Degraded)]   // plein à 80 % : alerte
    [InlineData(100, 4, HealthStatus.Unhealthy)]   // plein à 96 %
    [InlineData(0, 0, HealthStatus.Degraded)]
    public void Le_disque_alerte_a_80_pourcent(long total, long libre, HealthStatus attendu) =>
        Assert.Equal(attendu, SanteDisque.Evaluer(total, libre).Status);

    [Theory]
    [InlineData(null, "1.0.0", false)]     // pas de minimale : aucun contrôle
    [InlineData("1.4.0", "1.4.0", false)]
    [InlineData("1.4.0", "1.5.2", false)]
    [InlineData("1.4.0", "1.3.9", true)]
    [InlineData("1.4.0", "", true)]       // poste d'avant ce contrôle : forcément trop ancien
    public void Un_poste_sous_la_version_minimale_est_refuse(string? minimale, string poste, bool attendu) =>
        Assert.Equal(attendu, VersionPosteController.EstTropAncien(minimale, poste));
}
