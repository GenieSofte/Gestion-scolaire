using GenieSoft.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace GenieSoft.Persistence.Commun;

/// <summary>
/// Alimente EntiteBase.HorodatagesChamps automatiquement à chaque
/// SaveChanges — AUCUNE entité n'a besoin d'appeler quoi que ce soit
/// elle-même. C'est ce qui rend le mécanisme de suivi des changements
/// générique (spec "mécanisme de suivi des changements") : brancher un
/// SEUL intercepteur sur le DbContext, serveur ET client, suffit pour les
/// ~50 entités présentes et futures.
/// </summary>
public sealed class HorodatageChampsInterceptor : SaveChangesInterceptor
{
    private static readonly string[] ProprietesIgnorees =
    [
        nameof(EntiteBase.Id),
        nameof(EntiteBase.DateCreation),
        nameof(EntiteBase.DateModification),
        nameof(EntiteBase.HorodatagesChamps),
    ];

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Horodater(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Horodater(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void Horodater(DbContext? contexte)
    {
        if (contexte is null)
        {
            return;
        }

        var maintenant = DateTime.UtcNow;

        foreach (var entree in contexte.ChangeTracker.Entries<EntiteBase>())
        {
            if (entree.State is not (EntityState.Added or EntityState.Modified))
            {
                continue;
            }

            var horodatages = entree.Entity.ObtenirHorodatagesChamps();
            var unChampAChange = false;

            foreach (var propriete in entree.Properties)
            {
                var nom = propriete.Metadata.Name;
                if (Array.IndexOf(ProprietesIgnorees, nom) >= 0)
                {
                    continue;
                }

                if (entree.State == EntityState.Added || propriete.IsModified)
                {
                    horodatages[nom] = maintenant;
                    unChampAChange = true;
                }
            }

            if (unChampAChange)
            {
                entree.Entity.DefinirHorodatagesChamps(horodatages);
            }
        }
    }
}
