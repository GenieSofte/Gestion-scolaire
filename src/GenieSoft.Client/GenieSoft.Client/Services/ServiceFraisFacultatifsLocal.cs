using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

public sealed record ChoixFrais(Guid Id, string Nom);

/// <summary>Ce qu'un lot facture : <see cref="Ignores"/> compte les élèves qui l'ont déjà ou dont la classe n'a pas de tarif.</summary>
public sealed record ApercuFraisFacultatif(int Factures, int Ignores, decimal Total);

/// <summary>Finances, Travail 3c (§4.5) : un frais facultatif ajouté à un élève ou à un lot, par le moteur de la facturation automatique.
/// L'aperçu et l'application font le même calcul : ce qui est annoncé est ce qui est appliqué.</summary>
public interface IServiceFraisFacultatifs
{
    Task<(IReadOnlyList<ChoixFrais> Types, IReadOnlyList<ChoixFrais> Classes)> ChargerAsync(CancellationToken ct);

    /// <summary><paramref name="eleveIds"/> null : tous les élèves inscrits, ou ceux de <paramref name="classeId"/>.</summary>
    Task<ApercuFraisFacultatif> ApercuAsync(Guid typeId, IReadOnlyCollection<Guid>? eleveIds, Guid? classeId, CancellationToken ct);

    Task<ApercuFraisFacultatif> AppliquerAsync(Guid typeId, IReadOnlyCollection<Guid>? eleveIds, Guid? classeId, CancellationToken ct);
}

public sealed class ServiceFraisFacultatifsLocal : IServiceFraisFacultatifs
{
    public async Task<(IReadOnlyList<ChoixFrais> Types, IReadOnlyList<ChoixFrais> Classes)> ChargerAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var types = await contexte.TypesFrais.AsNoTracking()
            .Where(t => !t.EstSupprime && !t.Obligatoire && (t.EtablissementId == etablissementId || t.EtablissementId == null))
            .Select(t => new ChoixFrais(t.Id, t.Nom)).ToListAsync(ct);
        var classeIds = (await FacturationAutomatiqueLocale.InscriptionsActuellesAsync(contexte, etablissementId, null, ct)).Select(i => i.ClasseId).ToHashSet();
        var classes = await contexte.Classes.AsNoTracking().Where(c => classeIds.Contains(c.Id) && !c.EstSupprime)
            .Select(c => new ChoixFrais(c.Id, c.Nom)).ToListAsync(ct);
        return (types.OrderBy(t => t.Nom, StringComparer.CurrentCultureIgnoreCase).ToList(),
                classes.OrderBy(c => c.Nom, StringComparer.CurrentCultureIgnoreCase).ToList());
    }

    public async Task<ApercuFraisFacultatif> ApercuAsync(Guid typeId, IReadOnlyCollection<Guid>? eleveIds, Guid? classeId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var inscriptions = await CibleAsync(contexte, etablissementId, eleveIds, classeId, ct);
        return Resumer(inscriptions, await FacturationAutomatiqueLocale.CalculerAsync(contexte, etablissementId, inscriptions, typeId, ct));
    }

    public async Task<ApercuFraisFacultatif> AppliquerAsync(Guid typeId, IReadOnlyCollection<Guid>? eleveIds, Guid? classeId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.FraisParametrer, GardeDroits.RefusParametrageFrais);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var inscriptions = await CibleAsync(contexte, etablissementId, eleveIds, classeId, ct);
        // Un seul SaveChanges : tout le lot passe, ou rien ne passe.
        var crees = await FacturationAutomatiqueLocale.AppliquerAsync(contexte, etablissementId, inscriptions, "frais facultatif", ct, typeId);
        await contexte.SaveChangesAsync(ct);
        return Resumer(inscriptions, crees);
    }

    private static async Task<IReadOnlyList<Inscription>> CibleAsync(
        GenieSoftLocalDbContext contexte, Guid etablissementId, IReadOnlyCollection<Guid>? eleveIds, Guid? classeId, CancellationToken ct) =>
        (await FacturationAutomatiqueLocale.InscriptionsActuellesAsync(contexte, etablissementId, eleveIds, ct))
            .Where(i => classeId is null || i.ClasseId == classeId).ToList();

    private static ApercuFraisFacultatif Resumer(IReadOnlyCollection<Inscription> inscriptions, IReadOnlyList<Echeancier> frais)
    {
        var factures = frais.Select(f => f.EleveId).Distinct().Count();
        return new ApercuFraisFacultatif(factures, inscriptions.Count - factures, FacturationAutomatique.Total(frais));
    }
}
