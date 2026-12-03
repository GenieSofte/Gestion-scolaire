using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Le rapport d'une reprise à blanc : les anomalies à lire avant la mise en service, et le payé de chaque élève,
/// à comparer au franc près après la reprise réelle (<see cref="RepriseFinances.EcartsPaye"/>).</summary>
public sealed record RapportReprise(IReadOnlyList<string> Anomalies, IReadOnlyDictionary<Guid, decimal> PayeParEleve, int FraisAAppliquer)
{
    public bool EstPropre => Anomalies.Count == 0;

    public string Resume => EstPropre
        ? "Rapport de reprise prêt : aucune anomalie, la mise en service peut se faire."
        : $"Rapport de reprise prêt : {Anomalies.Count} anomalie{(Anomalies.Count > 1 ? "s" : "")} à vérifier avant la mise en service.";
}

/// <summary>Finances, Travail 6c : reprise à blanc. Elle lit la base du poste et ne modifie rien.</summary>
public static class RepriseFinances
{
    public static async Task<RapportReprise> AnalyserAsync(GenieSoftLocalDbContext contexte, Guid etablissementId, CancellationToken ct)
    {
        var frais = await contexte.Echeanciers.AsNoTracking().Where(e => e.EtablissementId == etablissementId && !e.EstSupprime).ToListAsync(ct);
        var paiements = await contexte.Paiements.AsNoTracking().Where(p => p.EtablissementId == etablissementId && !p.EstSupprime).ToListAsync(ct);
        var anomalies = new List<string>();

        var doublons = frais.Where(f => f.Etat == EtatEcheancier.Actif)
            .GroupBy(f => (f.EleveId, f.TypeFraisId, f.PeriodeFraisId, f.AnneeScolaireId)).Where(g => g.Count() > 1).ToList();
        if (doublons.Count > 0)
            anomalies.Add($"{Eleves(doublons.Select(g => g.Key.EleveId).Distinct().Count())} {(doublons.Count > 1 ? "ont" : "a")} le même frais en double ({doublons.Count} cas).");

        var centimes = frais.Count(f => f.MontantTotal != decimal.Truncate(f.MontantTotal) || f.MontantReduction != decimal.Truncate(f.MontantReduction));
        if (centimes > 0) anomalies.Add($"{centimes} frais {(centimes > 1 ? "ont" : "a")} des centimes : arrondis à valider.");

        var idsFrais = frais.Select(f => f.Id).ToHashSet();
        var orphelins = paiements.Count(p => !idsFrais.Contains(p.EcheancierId));
        if (orphelins > 0) anomalies.Add($"{orphelins} paiement{(orphelins > 1 ? "s ne sont rattachés" : " n'est rattaché")} à aucun frais.");

        // Les frais obligatoires que le rattrapage appliquera : calculés, pas ajoutés (CalculerAsync ne touche pas au contexte).
        var inscriptions = await FacturationAutomatiqueLocale.InscriptionsActuellesAsync(contexte, etablissementId, null, ct);
        var manquants = await FacturationAutomatiqueLocale.CalculerAsync(contexte, etablissementId, inscriptions, null, ct);
        if (manquants.Count > 0)
            anomalies.Add($"{Eleves(manquants.Select(m => m.EleveId).Distinct().Count())} sans frais obligatoire : {manquants.Count} frais seront appliqués.");

        var paye = paiements.GroupBy(p => p.EleveId).ToDictionary(g => g.Key, g => g.Sum(p => p.Montant));
        return new RapportReprise(anomalies, paye, manquants.Count);
    }

    /// <summary>Contrôle des totaux (§7.3) : les élèves dont le payé a changé d'un franc. Vide = la bascule peut se faire.</summary>
    public static IReadOnlyList<Guid> EcartsPaye(IReadOnlyDictionary<Guid, decimal> avant, IReadOnlyDictionary<Guid, decimal> apres) =>
        avant.Keys.Union(apres.Keys).Where(id => avant.GetValueOrDefault(id) != apres.GetValueOrDefault(id)).ToList();

    private static string Eleves(int n) => n > 1 ? $"{n} élèves" : $"{n} élève";
}
