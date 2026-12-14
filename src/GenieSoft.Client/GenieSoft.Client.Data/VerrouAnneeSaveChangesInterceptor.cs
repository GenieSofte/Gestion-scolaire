using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace GenieSoft.Client.Data;

/// <summary>Travail 24d : sur le poste, avant d'écrire, la même règle que le serveur à la synchronisation (ReglesStatutAnnee) : refus
/// immédiat, avec le même message, au lieu d'une anomalie plus tard. Ce qui arrive du serveur n'est pas vérifié ici.</summary>
public sealed class VerrouAnneeSaveChangesInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Verifier(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Verifier(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void Verifier(DbContext? contexte)
    {
        if (contexte is not GenieSoftLocalDbContext local || local.ApplicationDistanteEnCours) return;
        var anneesParEcole = new Dictionary<Guid, List<AnneeScolaire>>(); // une seule lecture par école, même pour une grosse sauvegarde
        foreach (var entree in local.ChangeTracker.Entries<EntiteBase>().ToList())
        {
            if (entree.State is not (EntityState.Added or EntityState.Modified)) continue;
            var annee = entree.Entity as AnneeScolaire ?? AnneeDe(local, entree.Entity, 0);
            if (annee is null) continue;
            var nomTable = entree.Entity.GetType().Name.ToLowerInvariant();
            var creation = entree.State == EntityState.Added;
            // RAPPORT §218 : statut calculé à partir des dates, même calcul et même jour (UTC) que le serveur.
            if (!anneesParEcole.TryGetValue(annee.EtablissementId, out var anneesEcole))
                anneesParEcole[annee.EtablissementId] = anneesEcole = local.Set<AnneeScolaire>().Where(a => a.EtablissementId == annee.EtablissementId).ToList();
            if (ReglesStatutAnnee.RefusPour(annee, anneesEcole, nomTable, creation, DateTime.UtcNow) is { } refus)
                throw new DomainException(refus);
        }
    }

    private static AnneeScolaire? AnneeDe(GenieSoftLocalDbContext contexte, object entite, int profondeur)
    {
        if (profondeur > 3) return null;
        foreach (var (propriete, tableParente) in ReglesStatutAnnee.LiensAnnee)
        {
            if (entite.GetType().GetProperty(propriete)?.GetValue(entite) is not Guid id || id == Guid.Empty) continue;
            var type = tableParente is null ? typeof(AnneeScolaire) : TypeDe(contexte, tableParente);
            if (type is null || contexte.Find(type, id) is not { } parente) continue;
            if (parente is AnneeScolaire annee) return annee;
            if (AnneeDe(contexte, parente, profondeur + 1) is { } trouvee) return trouvee;
        }
        return null;
    }

    private static Type? TypeDe(DbContext contexte, string nomTable) =>
        contexte.Model.GetEntityTypes().FirstOrDefault(t => t.ClrType.Name.Equals(nomTable, StringComparison.OrdinalIgnoreCase))?.ClrType;
}
