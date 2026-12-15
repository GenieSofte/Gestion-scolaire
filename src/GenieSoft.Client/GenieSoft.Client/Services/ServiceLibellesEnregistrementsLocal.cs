using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace GenieSoft.Client.Services;

/// <summary>Le nom lisible d'un enregistrement de ce poste, pour l'écran des anomalies de synchronisation (RAPPORT.md §225).</summary>
public interface IServiceLibellesEnregistrements
{
    /// <summary>Par identifiant : le nom de la personne (élève, enseignant, tuteur), sinon celui de l'élève concerné (note, paiement,
    /// inscription…), sinon le nom de l'enregistrement (classe, matière…). Absent quand le poste n'a pas l'enregistrement ou qu'il est
    /// d'une autre école : l'écran garde alors l'identifiant.</summary>
    Task<IReadOnlyDictionary<Guid, string>> ResoudreAsync(IReadOnlyCollection<(string Table, Guid Id)> enregistrements, CancellationToken ct);
}

public sealed class ServiceLibellesEnregistrementsLocal : IServiceLibellesEnregistrements
{
    public async Task<IReadOnlyDictionary<Guid, string>> ResoudreAsync(IReadOnlyCollection<(string Table, Guid Id)> enregistrements, CancellationToken ct)
    {
        var libelles = new Dictionary<Guid, string>();
        if (enregistrements.Count == 0) return libelles;
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var ecole = ConfigurationClient.Actuelle.EtablissementId;
        // Le nom de table d'une ligne est celui de son entité, en minuscules (OutboxSaveChangesInterceptor).
        var types = contexte.Model.GetEntityTypes().Where(t => typeof(EntiteBase).IsAssignableFrom(t.ClrType))
            .GroupBy(t => t.ClrType.Name.ToLowerInvariant()).ToDictionary(g => g.Key, g => g.First().ClrType);
        foreach (var (table, id) in enregistrements.Distinct())
        {
            if (types.TryGetValue(table, out var type) && await contexte.FindAsync(type, [id], ct) is { } entite
                && await LibelleAsync(contexte, contexte.Entry(entite), ecole, ct) is { } libelle)
                libelles[id] = libelle;
        }
        return libelles;
    }

    private static async Task<string?> LibelleAsync(GenieSoftLocalDbContext contexte, EntityEntry entree, Guid ecole, CancellationToken ct)
    {
        object? Valeur(string propriete) => entree.Metadata.FindProperty(propriete) is null ? null : entree.Property(propriete).CurrentValue;
        if (Valeur("EtablissementId") is Guid etablissement && etablissement != ecole) return null; // une autre école : jamais son nom
        if (Valeur("Prenom") is string prenom && Valeur("Nom") is string nom) return $"{prenom} {nom}";
        if (Valeur("EleveId") is Guid eleveId)
            return await contexte.Eleves.FindAsync([eleveId], ct) is { } eleve && eleve.EtablissementId == ecole ? $"{eleve.Prenom} {eleve.Nom}" : null;
        return (Valeur("NomComplet") ?? Valeur("Nom") ?? Valeur("Libelle")) as string;
    }
}
