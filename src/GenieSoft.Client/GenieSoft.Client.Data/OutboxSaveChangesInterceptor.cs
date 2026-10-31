using System.Text.Json;
using GenieSoft.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace GenieSoft.Client.Data;

/// <summary>
/// Remplit l'Outbox automatiquement à chaque SaveChanges — la contrepartie
/// client de HorodatageChampsInterceptor (Persistence.Commun) : là où
/// celui-ci alimente EntiteBase.HorodatagesChamps, celui-ci lit le résultat
/// pour produire la ligne ChangementSortant correspondante. Les deux
/// s'exécutent dans le même SavingChanges, HorodatageChampsInterceptor
/// DOIT être enregistré avant celui-ci (ordre d'AddInterceptors) pour que
/// les horodatages soient déjà à jour quand celui-ci les lit.
/// </summary>
public sealed class OutboxSaveChangesInterceptor : SaveChangesInterceptor
{
    /// <summary>Tables que le serveur refuse PAR CONCEPTION via la synchronisation générique
    /// (voir PousserChangementsHandler, mêmes 3 noms exacts) : la gestion des comptes/rôles et
    /// l'identité de l'appareil ne passent que par leurs endpoints dédiés. Avant ce correctif
    /// (Point 4 de l'audit, 2026-10-24), toute écriture locale sur "utilisateur" — par ex.
    /// ServiceAuthLocale qui met à jour DerniereConnexion à CHAQUE connexion hors-ligne — finissait
    /// dans l'Outbox, était rejetée à chaque synchro, puis mise en quarantaine après 3 tentatives :
    /// le compteur « Anomalies de synchronisation » grossissait à chaque connexion hors-ligne.</summary>
    private static readonly HashSet<string> TablesExcluesDeLOutbox = ["utilisateur", "utilisateurrole", "appareil"];

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Enfiler(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Enfiler(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void Enfiler(DbContext? contexte)
    {
        if (contexte is not GenieSoftLocalDbContext contexteLocal || contexteLocal.ApplicationDistanteEnCours)
        {
            return;
        }

        var maintenant = DateTime.UtcNow;

        // ToList() : Add() plus bas modifie le ChangeTracker pendant qu'on
        // itère dessus si on ne matérialise pas d'abord l'instantané des
        // entrées existantes — InvalidOperationException sinon.
        foreach (var entree in contexteLocal.ChangeTracker.Entries<EntiteBase>().ToList())
        {
            if (entree.State is not (EntityState.Added or EntityState.Modified))
            {
                continue;
            }

            var nomTable = entree.Entity.GetType().Name.ToLowerInvariant();
            if (TablesExcluesDeLOutbox.Contains(nomTable))
            {
                continue;
            }

            var typeOperation = entree.State == EntityState.Added ? "Creation" : "Modification";

            var champs = new Dictionary<string, object?>();
            foreach (var propriete in entree.Properties)
            {
                if (propriete.IsModified || entree.State == EntityState.Added)
                {
                    champs[propriete.Metadata.Name] = propriete.CurrentValue;
                }
            }

            var changement = new ChangementSortant(
                nomTable, entree.Entity.Id, typeOperation,
                JsonSerializer.Serialize(champs), entree.Entity.HorodatagesChamps, maintenant, AuteurSaisies.UtilisateurId);

            contexteLocal.ChangementsSortants.Add(changement);
        }
    }
}
