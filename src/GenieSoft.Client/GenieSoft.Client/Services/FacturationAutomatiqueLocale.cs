using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Le poste applique le moteur du domaine (<see cref="FacturationAutomatique"/>, Finances, Travail 2a) : il ajoute au contexte les
/// frais obligatoires manquants, sans enregistrer. L'appelant enregistre dans la même transaction que son geste (inscription, tarif) :
/// jamais d'élève inscrit sans ses frais, jamais de frais sans trace au journal.</summary>
public static class FacturationAutomatiqueLocale
{
    /// <summary>Frais manquants des <paramref name="inscriptions"/> données, ajoutés au contexte et journalisés en une entrée.
    /// <paramref name="typeChoisi"/> : ce seul type, facultatif compris (Travail 3c) ; sinon les obligatoires.</summary>
    public static async Task<IReadOnlyList<Echeancier>> AppliquerAsync(
        GenieSoftLocalDbContext contexte, Guid etablissementId, IReadOnlyCollection<Inscription> inscriptions, string origine, CancellationToken ct,
        Guid? typeChoisi = null)
    {
        var crees = await CalculerAsync(contexte, etablissementId, inscriptions, typeChoisi, ct);
        contexte.Echeanciers.AddRange(crees);
        if (crees.Count > 0)
        {
            JournalAuditDecisions.Ajouter(contexte, ActionsAudit.FacturationAutomatique, nameof(Echeancier), null,
                new Dictionary<string, object?>
                {
                    ["Origine"] = origine,
                    ["Eleves"] = crees.Select(f => f.EleveId).Distinct().Count(),
                    ["Frais"] = crees.Count,
                    ["Total"] = FacturationAutomatique.Total(crees),
                    ["ElevesConcernes"] = crees.Select(f => f.EleveId).Distinct().ToList(),
                },
                module: ModulesAudit.Frais);
        }

        return crees;
    }

    /// <summary>L'aperçu (Travail 3a) : les mêmes frais qu'<see cref="AppliquerAsync"/>, sans rien ajouter au contexte. Ce qui est annoncé
    /// est donc toujours ce qui est appliqué.</summary>
    public static async Task<IReadOnlyList<Echeancier>> CalculerAsync(
        GenieSoftLocalDbContext contexte, Guid etablissementId, IReadOnlyCollection<Inscription> inscriptions, Guid? typeChoisi, CancellationToken ct)
    {
        if (inscriptions.Count == 0) return [];
        var etablissement = await contexte.Etablissements.AsNoTracking().FirstOrDefaultAsync(e => e.Id == etablissementId, ct);
        if (etablissement is null) return [];

        var types = await contexte.TypesFrais.AsNoTracking()
            .Where(t => !t.EstSupprime && (typeChoisi == null ? t.Obligatoire : t.Id == typeChoisi) && (t.EtablissementId == etablissementId || t.EtablissementId == null)).ToListAsync(ct);
        if (types.Count == 0) return [];
        var grilles = await contexte.GrillesTarifaires.AsNoTracking().Where(g => g.EtablissementId == etablissementId && !g.EstSupprime).ToListAsync(ct);
        var exclusions = await contexte.ClassesExcluesFrais.AsNoTracking().Where(x => x.EtablissementId == etablissementId && !x.EstSupprime).ToListAsync(ct);
        var echeances = await contexte.EcheancesFrais.AsNoTracking().Where(e => e.EtablissementId == etablissementId && !e.EstSupprime).ToListAsync(ct);
        var classeIds = inscriptions.Select(i => i.ClasseId).Distinct().ToList();
        var classes = await contexte.Classes.AsNoTracking().Where(c => classeIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, ct);
        var eleveIds = inscriptions.Select(i => i.EleveId).Distinct().ToList();
        // Archivés compris : un identifiant déjà porté par une ligne archivée doit être évité (Echeancier.IdentifiantLibre).
        var existants = (await contexte.Echeanciers.AsNoTracking()
                .Where(e => e.EtablissementId == etablissementId && eleveIds.Contains(e.EleveId)).ToListAsync(ct))
            .ToLookup(e => e.EleveId);

        var crees = new List<Echeancier>();
        foreach (var inscription in inscriptions)
        {
            if (!classes.TryGetValue(inscription.ClasseId, out var classe) || classe.EstSupprime) continue;
            var frais = FacturationAutomatique.FraisManquants(etablissementId, inscription.EleveId, classe, etablissement.Secteur,
                inscription.AnneeScolaireId, types, grilles, exclusions, echeances, existants[inscription.EleveId], typeChoisi);
            crees.AddRange(frais);
        }

        return crees;
    }

    /// <summary>Rattrapage (Travail 2a ; repris après synchronisation au Travail 3) : les frais obligatoires manquants de tous les élèves inscrits
    /// sur l'année active. Sans doublon : un frais déjà présent est reconnu par sa clé.</summary>
    public static async Task<IReadOnlyList<Echeancier>> RattraperAsync(
        GenieSoftLocalDbContext contexte, Guid etablissementId, string origine, CancellationToken ct)
    {
        return await AppliquerAsync(contexte, etablissementId, await InscriptionsActuellesAsync(contexte, etablissementId, null, ct), origine, ct);
    }

    /// <summary>L'inscription de l'année active de chaque élève actif (de <paramref name="eleveIds"/>, ou de tous).</summary>
    public static async Task<IReadOnlyList<Inscription>> InscriptionsActuellesAsync(
        GenieSoftLocalDbContext contexte, Guid etablissementId, IReadOnlyCollection<Guid>? eleveIds, CancellationToken ct)
    {
        var annees = await new LocalAnneeScolaireRepository(contexte).ObtenirToutesAsync(etablissementId, ct);
        if (AnneeScolaire.Active(annees, DateTime.UtcNow) is not { } annee) return [];
        var inscriptions = await contexte.Inscriptions.AsNoTracking()
            .Where(i => i.EtablissementId == etablissementId && i.AnneeScolaireId == annee.Id && !i.EstSupprime
                        && (eleveIds == null || eleveIds.Contains(i.EleveId))).ToListAsync(ct);
        var actifs = (await contexte.Eleves.AsNoTracking().Where(e => e.EtablissementId == etablissementId && e.Actif && !e.EstSupprime)
            .Select(e => e.Id).ToListAsync(ct)).ToHashSet();
        inscriptions = inscriptions.Where(i => actifs.Contains(i.EleveId)).ToList(); // un élève parti n'est plus facturé
        // Une seule inscription par élève et par année ; la plus récente fait foi si un ancien poste en a laissé deux.
        return inscriptions.GroupBy(i => i.EleveId).Select(g => g.OrderByDescending(i => i.DateCreation).First()).ToList();
    }
}
