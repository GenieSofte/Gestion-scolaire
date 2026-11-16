using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Élèves dont le bulletin ne peut pas être remis (RAPPORT.md §137), quand Paramètres › Académique › Règles active
/// « Blocage du bulletin en cas d'impayé ».</summary>
public interface IServiceImpayesBulletin
{
    /// <summary>Montant échu restant dû par élève bloqué ; vide si le blocage est désactivé. Seuls comptent les échéanciers de
    /// <paramref name="anneeScolaireId"/>, l'année du bulletin (RAPPORT.md §153) ; null : toutes les années.</summary>
    Task<IReadOnlyDictionary<Guid, decimal>> ElevesBloquesAsync(Guid? anneeScolaireId, CancellationToken ct);
}

/// <summary>
/// Un élève est bloqué s'il a au moins une échéance dont la date est passée et qui n'est pas entièrement réglée. Une échéance
/// sans date n'est jamais échue. Seule la remise est bloquée (export PDF ou Word, impression) : le calcul, la consultation et le
/// conseil de classe restent possibles. Tout est lu sur le poste.
/// </summary>
public sealed class ServiceImpayesBulletin : IServiceImpayesBulletin
{
    private readonly IEtablissementRepository _etablissement;
    private readonly IEcheancierRepository _echeanciers;

    public ServiceImpayesBulletin(IEtablissementRepository etablissement, IEcheancierRepository echeanciers)
    {
        _etablissement = etablissement;
        _echeanciers = echeanciers;
    }

    public async Task<IReadOnlyDictionary<Guid, decimal>> ElevesBloquesAsync(Guid? anneeScolaireId, CancellationToken ct)
    {
        var etablissement = await _etablissement.ObtenirEtablissementAsync(ct);
        if (!etablissement.BlocageBulletinSiImpaye)
            return new Dictionary<Guid, decimal>();

        return Calculer(await _echeanciers.ObtenirEcheanciersAsync(ct), DateTime.Today, anneeScolaireId);
    }

    /// <summary>Somme, par élève, des soldes positifs des échéances strictement antérieures à <paramref name="aujourdhui"/>, de l'année
    /// <paramref name="anneeScolaireId"/> (une dette d'une autre année ne bloque pas ; une ligne ancienne sans année compte, faute de mieux).</summary>
    public static IReadOnlyDictionary<Guid, decimal> Calculer(IEnumerable<EcheancierApiDto> echeanciers, DateTime aujourdhui, Guid? anneeScolaireId = null) =>
        echeanciers
            .Where(e => anneeScolaireId is null || e.AnneeScolaireId is null || e.AnneeScolaireId == anneeScolaireId)
            .Where(e => e.Solde > 0m && e.Echeance is { } date && date.Date < aujourdhui.Date)
            .GroupBy(e => e.EleveId)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.Solde));

    /// <summary>« 25 000 FCFA », comme les écrans Finances.</summary>
    public static string Montant(decimal montant) =>
        $"{montant.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ")} FCFA";

    /// <summary>Message d'un export refusé pour un élève.</summary>
    public static string MessageEleveBloque(string nom, decimal montant) =>
        $"Le bulletin de {nom} ne peut pas être exporté ni imprimé : {Montant(montant)} d'échéances échues restent à régler. "
        + "Enregistrez le paiement dans Finances, ou désactivez ce blocage dans Paramètres › Académique › Règles.";
}
