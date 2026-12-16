using GenieSoft.Domain.Common;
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
            // §231 : le code de l'école dans le lien des cartes, avec la clé ; tiré au hasard jusqu'à en trouver un libre.
            var aServir = await contexte.Etablissements.Where(e => e.CleVerificationCarte == null || e.CodeEcoleCarte == null)
                .ToListAsync(cancellationToken);
            if (aServir.Count == 0) return;

            var maintenant = DateTime.UtcNow;
            var pris = (await contexte.Etablissements.Where(e => e.CodeEcoleCarte != null).Select(e => e.CodeEcoleCarte!)
                .ToListAsync(cancellationToken)).ToHashSet();
            foreach (var etablissement in aServir)
            {
                etablissement.AttribuerCleVerificationCarte(maintenant);
                if (etablissement.CodeEcoleCarte is not null) continue;
                string code;
                do code = CodeVerificationCarte.NouveauCode(CodeVerificationCarte.LongueurCodeEcole);
                while (!pris.Add(code));
                etablissement.AttribuerCodeEcoleCarte(code, maintenant);
            }

            await contexte.SaveChangesAsync(cancellationToken);
            journal.LogInformation("Clé et code des cartes attribués à {Nombre} établissement(s).", aServir.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            journal.LogWarning(ex, "Attribution des clés de vérification des cartes impossible ; nouvel essai au prochain démarrage.");
        }
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
