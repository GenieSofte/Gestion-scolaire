using GenieSoft.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace GenieSoft.Api.Services;

/// <summary>Travail 13d : la base répond-elle ? Aucun détail technique dans la réponse publique.</summary>
public sealed class SanteBaseDeDonnees(GenieSoftDbContext contexte) : IHealthCheck
{
    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            return await contexte.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy("Base joignable.")
                : HealthCheckResult.Unhealthy("Base injoignable.");
        }
        catch (Exception)
        {
            return HealthCheckResult.Unhealthy("Base injoignable.");
        }
    }
}

/// <summary>Travail 13d : alerte (Degraded) quand le disque du serveur est plein à 80 % ou plus, panne (Unhealthy) à 95 %.</summary>
public sealed class SanteDisque : IHealthCheck
{
    /// <inheritdoc />
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var disque = new DriveInfo(Path.GetPathRoot(AppContext.BaseDirectory) ?? "/");
        return Task.FromResult(Evaluer(disque.TotalSize, disque.AvailableFreeSpace));
    }

    /// <summary>Classe l'occupation du disque : sain, alerte à 80 %, panne à 95 %.</summary>

    public static HealthCheckResult Evaluer(long total, long libre)
    {
        if (total <= 0) return HealthCheckResult.Degraded("Espace disque inconnu.");
        var occupe = 100.0 * (total - libre) / total;
        var texte = $"Disque occupé à {occupe:0} %.";
        return occupe >= 95 ? HealthCheckResult.Unhealthy(texte) : occupe >= 80 ? HealthCheckResult.Degraded(texte) : HealthCheckResult.Healthy(texte);
    }
}
