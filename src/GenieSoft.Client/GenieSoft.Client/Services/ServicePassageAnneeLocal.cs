using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Bilan d'une préparation d'année, pour le message de réussite.</summary>
public sealed record BilanPassageAnnee(Guid AnneeId, string Libelle, int NombreClasses, int NombrePeriodes);

/// <summary>Travail 12d : prépare l'année suivante sur le poste (hors ligne), en une seule sauvegarde avec trace d'audit ; la
/// synchronisation l'envoie ensuite au serveur. L'année créée est « En préparation » : la direction l'ouvre quand elle est prête.</summary>
public sealed class ServicePassageAnneeLocal
{
    public async Task<BilanPassageAnnee> PreparerAsync(Guid anneeSourceId, string libelle, DateTime debut, DateTime fin, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.AnneeScolaireCreer, GardeDroits.MessageRefus("préparer l'année suivante"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var annees = await contexte.AnneesScolaires.Where(a => a.EtablissementId == etablissementId).ToListAsync(ct);
        var source = annees.FirstOrDefault(a => a.Id == anneeSourceId && !a.EstSupprime)
            ?? throw new DomainException("L'année de départ est introuvable. Actualisez la liste puis réessayez.");
        var classes = await contexte.Classes.Where(c => c.AnneeScolaireId == anneeSourceId).ToListAsync(ct);
        var periodes = await contexte.PeriodesNotation.Where(p => p.AnneeScolaireId == anneeSourceId).ToListAsync(ct);

        var r = PassageAnnee.Preparer(source, classes, periodes, annees, libelle, debut, fin, DateTime.UtcNow);

        // Même règle qu'à la synchronisation (CoherenceLiens.Classe) : une copie mal rangée y serait rejetée, on arrête avant d'écrire.
        var niveaux = await contexte.NiveauxClasses.AsNoTracking().Where(n => n.EtablissementId == etablissementId).ToDictionaryAsync(n => n.Id, ct);
        var malRangees = r.Classes
            .Where(c => niveaux.TryGetValue(c.NiveauClasseId, out var n) && CoherenceLiens.Classe(c.Cycle, n.Cycle, n.Nom) is not null)
            .Select(c => $"« {c.Nom} »")
            .ToList();
        if (malRangees.Count > 0)
            throw new DomainException($"Classe(s) dans un autre cycle que leur niveau : {string.Join(", ", malRangees)}. Corrigez leur cycle (Classes › Modifier), puis préparez l'année suivante.");

        // Même règle qu'à la synchronisation (ReglesNomClasse, §237) : la seconde copie d'un même nom y serait rejetée.
        var doublons = r.Classes
            .GroupBy(c => ReglesNomClasse.Cle(c.Nom))
            .Where(g => g.Count() > 1)
            .Select(g => string.Join(" et ", g.Select(c => $"« {c.Nom} »")))
            .ToList();
        if (doublons.Count > 0)
            throw new DomainException($"Plusieurs classes portent le même nom : {string.Join(" ; ", doublons)}. Renommez ou archivez l'une d'elles (Classes), puis préparez l'année suivante.");

        contexte.AnneesScolaires.Add(r.Annee);
        contexte.Classes.AddRange(r.Classes);
        contexte.PeriodesNotation.AddRange(r.Periodes);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(AnneeScolaire), r.Annee.Id,
            new System.Collections.Generic.Dictionary<string, object?>
            {
                ["Libelle"] = r.Annee.Libelle,
                ["PrepareeDepuis"] = source.Libelle,
                ["Classes"] = r.Classes.Count,
                ["Periodes"] = r.Periodes.Count,
            }, module: ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);

        return new BilanPassageAnnee(r.Annee.Id, r.Annee.Libelle, r.Classes.Count, r.Periodes.Count);
    }
}
