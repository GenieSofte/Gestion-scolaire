using GenieSoft.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Api.Services;

/// <summary>
/// Au démarrage du serveur, donne une clé de vérification des cartes (RAPPORT.md §127.7, lot 6) à chaque établissement créé avant le lot 6. Passe par EF
/// et non par la migration SQL : les intercepteurs datent le champ et journalisent le changement, si bien que les postes reçoivent la clé à leur
/// prochaine synchronisation. Sans effet une fois toutes les clés attribuées ; un échec (base pas encore migrée…) est journalisé, jamais bloquant.
/// </summary>
public sealed class AttributionClesVerificationCartes(IServiceScopeFactory scopes, ILogger<AttributionClesVerificationCartes> journal) : IHostedService
{
    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var contexte = scope.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
            var sansCle = await contexte.Etablissements.Where(e => e.CleVerificationCarte == null).ToListAsync(cancellationToken);
            if (sansCle.Count == 0) return;

            var maintenant = DateTime.UtcNow;
            foreach (var etablissement in sansCle) etablissement.AttribuerCleVerificationCarte(maintenant);
            await contexte.SaveChangesAsync(cancellationToken);
            journal.LogInformation("Clé de vérification des cartes attribuée à {Nombre} établissement(s).", sansCle.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            journal.LogWarning(ex, "Attribution des clés de vérification des cartes impossible ; nouvel essai au prochain démarrage.");
        }
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
