using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Client.Services;

/// <summary>Noms lisibles des types, périodes et niveaux d'un établissement, chargés UNE fois pour décrire plusieurs tarifs dans le journal d'audit.</summary>
internal sealed class NomsFrais
{
    public required Dictionary<Guid, string> Types { get; init; }

    public required Dictionary<Guid, string> Periodes { get; init; }

    public required Dictionary<Guid, string> Niveaux { get; init; }
}

/// <summary>Description d'un tarif pour le journal d'audit (RAPPORT.md §100, Phase 1) : les NOMS sont
/// consignés avec le montant — un identifiant seul ne dirait plus rien le jour où le type ou le niveau
/// est renommé ou archivé. Renvoie des paires clé/valeur (pas une chaîne pré-formatée) : voir
/// JournalAuditDecisions, qui sérialise elle-même en JSON pour une colonne Postgres jsonb (22P02 corrigé
/// le 2026-10-17).</summary>
internal static class AuditFrais
{
    public static async Task<NomsFrais> ChargerNomsAsync(GenieSoftLocalDbContext contexte, Guid etablissementId, CancellationToken ct)
    {
        var types = await new LocalTypeFraisRepository(contexte).ObtenirTousAsync(etablissementId, ct);
        var periodes = await new LocalPeriodeFraisRepository(contexte).ObtenirTousAsync(etablissementId, ct);
        var niveaux = await new LocalNiveauClasseRepository(contexte).ObtenirTousAsync(etablissementId, ct);

        return new NomsFrais
        {
            Types = types.ToDictionary(t => t.Id, t => t.Nom),
            Periodes = periodes.ToDictionary(p => p.Id, p => p.Libelle),
            Niveaux = niveaux.ToDictionary(n => n.Id, n => n.Nom),
        };
    }

    public static IReadOnlyDictionary<string, object?> Tarif(GrilleTarifaire grille, NomsFrais noms) =>
        new Dictionary<string, object?>
        {
            ["Type"] = Nom(noms.Types, grille.TypeFraisId),
            ["Periode"] = Nom(noms.Periodes, grille.PeriodeFraisId),
            ["Niveau"] = grille.NiveauClasseId is { } niveau ? Nom(noms.Niveaux, niveau) : "(tous niveaux)",
            ["Montant"] = grille.Montant,
        };

    private static string Nom(Dictionary<Guid, string> noms, Guid id) => noms.GetValueOrDefault(id, "?");
}
