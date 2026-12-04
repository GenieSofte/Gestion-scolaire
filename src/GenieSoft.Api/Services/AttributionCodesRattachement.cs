using GenieSoft.Domain.Entities;
using GenieSoft.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Api.Services;

/// <summary>
/// Au démarrage du serveur, donne un code de rattachement des postes (2026-10-28) à chaque école créée avant ce code. Même principe
/// qu'<see cref="AttributionClesVerificationCartes"/> : sans effet une fois toutes les écoles servies ; un échec est journalisé, jamais bloquant.
/// </summary>
public sealed class AttributionCodesRattachement(IServiceScopeFactory scopes, ILogger<AttributionCodesRattachement> journal) : IHostedService
{
    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var contexte = scope.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
            var sansCode = await contexte.Etablissements
                .Where(e => !e.EstSupprime && !contexte.CodesRattachement.Any(c => c.EtablissementId == e.Id))
                .Select(e => e.Id)
                .ToListAsync(cancellationToken);
            if (sansCode.Count == 0) return;

            var maintenant = DateTime.UtcNow;
            foreach (var etablissementId in sansCode) contexte.CodesRattachement.Add(new CodeRattachementEtablissement(etablissementId, maintenant));
            await contexte.SaveChangesAsync(cancellationToken);
            journal.LogInformation("Code de rattachement attribué à {Nombre} établissement(s).", sansCode.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            journal.LogWarning(ex, "Attribution des codes de rattachement impossible ; nouvel essai au prochain démarrage.");
        }
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
