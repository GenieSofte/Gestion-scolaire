using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace GenieSoft.Infrastructure.Persistence;

/// <summary>
/// Journalise automatiquement dans ChangementServeur toute écriture sur une
/// entité synchronisable qui porte un établissement — même quand elle ne
/// passe pas par PousserChangementsHandler (amorçage, création manuelle
/// d'utilisateur, etc.). Couvre les deux familles résolues par
/// EntiteEtablissementHelper : les sous-types d'EntiteEtablissement
/// (établissement obligatoire) et les entités IEntiteHybrideEtablissement
/// (ligne système si l'établissement résolu est null — jamais journalisée
/// ici, par design). Pour Permission/Role (étape 5) ce n'est pas un
/// problème : ils sont déjà semés identiquement partout via HasData. Ce
/// n'est PAS le cas des entités marquées IEntiteHybrideEtablissement
/// (introduites à partir de l'étape 6, sous-projet 2) : aucune n'a de
/// ligne système semée via HasData à ce jour. Tant qu'aucune n'existe, ne
/// pas journaliser est sans conséquence — mais si une ligne système est un
/// jour créée pour l'une d'elles sans HasData, aucune base cliente ne la
/// recevra jamais (cet intercepteur ne la journalise pas, et rien d'autre
/// ne la sème ou ne la synchronise). Point de vigilance connu pour qui
/// conçoit le sous-projet 3 (branchement de l'UI sur les dépôts locaux),
/// non traité dans ce lot.
///
/// N'écrit PAS en double avec PousserChangementsHandler, qui journalise déjà
/// explicitement chaque changement poussé (avec le VRAI IdChangementClient
/// du client, indispensable à sa déduplication) : cet intercepteur relit le
/// ChangeTracker pour les lignes ChangementServeur déjà ajoutées dans le
/// MÊME SaveChanges avant d'en ajouter une nouvelle.
/// </summary>
public sealed class JournalisationServeurInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Journaliser(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Journaliser(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void Journaliser(DbContext? contexte)
    {
        if (contexte is null)
        {
            return;
        }

        var maintenant = DateTime.UtcNow;
        var dejaJournalises = contexte.ChangeTracker.Entries<ChangementServeur>()
            .Where(e => e.State == EntityState.Added)
            .Select(e => (e.Entity.EtablissementId, e.Entity.NomTable, e.Entity.EnregistrementId))
            .ToHashSet();

        foreach (var entree in contexte.ChangeTracker.Entries<EntiteBase>().ToList())
        {
            if (entree.State is not (EntityState.Added or EntityState.Modified))
            {
                continue;
            }

            var nomTable = entree.Entity.GetType().Name.ToLowerInvariant();
            if (EntitesSynchronisables.ObtenirType(nomTable) is null)
            {
                continue;
            }

            var etablissementId = EntiteEtablissementHelper.ObtenirEtablissementId(entree.Entity);
            if (etablissementId is null)
            {
                continue;
            }

            var cle = (etablissementId.Value, nomTable, entree.Entity.Id);
            if (dejaJournalises.Contains(cle))
            {
                continue;
            }

            var typeOperation = entree.State == EntityState.Added ? "Creation" : "Modification";
            contexte.Add(new ChangementServeur(
                etablissementId.Value, nomTable, entree.Entity.Id, typeOperation,
                Guid.NewGuid(), maintenant));
        }
    }
}
