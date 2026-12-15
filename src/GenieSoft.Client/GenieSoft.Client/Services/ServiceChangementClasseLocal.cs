using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Une classe proposée pour le changement : même année, pas archivée, pas la classe actuelle. Une classe complète reste listée,
/// grisée, avec son effectif (« 40 / 40 »).</summary>
public sealed record ClassePossible(Guid Id, string Nom, int Effectif, int? Capacite)
{
    public bool Complete => Capacite is { } c && Effectif >= c;
    public string TexteEffectif => Capacite is { } c ? $"{Effectif} / {c}" : $"{Effectif} élève(s)";
}

/// <summary>Ce que le changement fait, annoncé avant de valider et rendu après : c'est le même calcul. Reste à payer null : ce compte ne
/// consulte pas les frais, ils ne sont pas sur ce poste (jamais un faux « 0 »). NotesNonComptees : par matière que le niveau de la
/// nouvelle classe n'a pas, les notes de l'ancienne classe que son bulletin ne comptera pas (§225).</summary>
public sealed record ApercuChangementClasse(
    string Eleve, string ClasseActuelle, string ClasseCible, bool MemeNiveau, int NotesNonDeplacees,
    decimal? ResteAPayerAvant, decimal? ResteAPayerApres, IReadOnlyList<string> FraisAAjuster,
    IReadOnlyList<(string Matiere, int Notes)> NotesNonComptees);

public interface IServiceChangementClasse
{
    Task<IReadOnlyList<ClassePossible>> ClassesPossiblesAsync(Guid eleveId, CancellationToken ct);
    Task<ApercuChangementClasse> ApercuAsync(Guid eleveId, Guid classeCibleId, CancellationToken ct);
    Task<ApercuChangementClasse> ChangerAsync(Guid eleveId, Guid classeCibleId, string? motif, CancellationToken ct);
}

/// <summary>
/// Changement de classe en cours d'année (RAPPORT.md §223). La même inscription change de classe (jamais supprimée ni recréée) : paiements,
/// reçus, documents et historique restent attachés. Les notes restent dans les évaluations de l'ancienne classe ; le bulletin de la nouvelle
/// les compte, sauf dans une matière que son niveau n'a pas (RAPPORT.md §224, MoteurBulletin.EvaluationRetenue).
/// Frais : même niveau, rien ne change ; autre niveau, les frais pas encore payés passent au tarif du nouveau niveau, les frais déjà payés
/// restent tels quels et sont signalés « à ajuster dans Finances » (un montant payé ne se modifie plus, règle d'Echeancier.Modifier).
/// Un changement de niveau exige de consulter et modifier les frais : sans echeancier.consulter, les frais ne sont pas sur le poste et le
/// moteur les recréerait (le secrétariat change donc de classe dans le même niveau seulement).
/// Une année clôturée est refusée à l'enregistrement par VerrouAnneeSaveChangesInterceptor.
/// </summary>
public sealed class ServiceChangementClasseLocal : IServiceChangementClasse
{
    public const int MotifMax = 250;
    public const string MessageMotifObligatoire = "Indiquez le motif du changement de classe : il est noté au journal.";

    private static Guid Ecole => ConfigurationClient.Actuelle.EtablissementId;

    public async Task<IReadOnlyList<ClassePossible>> ClassesPossiblesAsync(Guid eleveId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var inscription = await InscriptionAsync(contexte, eleveId, ct);
        var classes = await contexte.Classes.AsNoTracking()
            .Where(c => c.EtablissementId == Ecole && c.AnneeScolaireId == inscription.AnneeScolaireId && !c.EstSupprime && c.Id != inscription.ClasseId)
            .OrderBy(c => c.Nom).ToListAsync(ct);
        var effectifs = await EffectifsAsync(contexte, classes.Select(c => c.Id).ToList(), ct);
        return classes.Select(c => new ClassePossible(c.Id, c.Nom, effectifs.GetValueOrDefault(c.Id), c.Capacite)).ToList();
    }

    public async Task<ApercuChangementClasse> ApercuAsync(Guid eleveId, Guid classeCibleId, CancellationToken ct)
    {
        // Rien n'est enregistré : le contexte est jeté avec ses changements. L'aperçu passe par le même calcul que le changement.
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await PreparerAsync(contexte, eleveId, classeCibleId, ct);
    }

    public async Task<ApercuChangementClasse> ChangerAsync(Guid eleveId, Guid classeCibleId, string? motif, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.InscriptionChangerClasse, GardeDroits.MessageRefus("changer un élève de classe"));
        var motifPropre = string.IsNullOrWhiteSpace(motif) ? throw new DomainException(MessageMotifObligatoire) : motif.Trim();
        if (motifPropre.Length > MotifMax)
            throw new DomainException($"Le motif ne doit pas dépasser {MotifMax} caractères.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var resultat = await PreparerAsync(contexte, eleveId, classeCibleId, ct);
        var inscription = await InscriptionAsync(contexte, eleveId, ct);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(Inscription), inscription.Id,
            new Dictionary<string, object?>
            {
                ["Eleve"] = resultat.Eleve,
                ["Classe"] = resultat.ClasseCible,
                ["Motif"] = motifPropre,
                ["NotesNonDeplacees"] = resultat.NotesNonDeplacees,
                ["ResteAPayer"] = resultat.ResteAPayerApres,
            },
            new Dictionary<string, object?> { ["Classe"] = resultat.ClasseActuelle, ["ResteAPayer"] = resultat.ResteAPayerAvant },
            ModulesAudit.Eleve);
        // Une seule transaction : la classe, les frais recalculés et la trace au journal, jamais l'un sans l'autre.
        await contexte.SaveChangesAsync(ct);
        return resultat;
    }

    /// <summary>Applique le changement au contexte (classe, frais), sans enregistrer.</summary>
    private static async Task<ApercuChangementClasse> PreparerAsync(GenieSoftLocalDbContext contexte, Guid eleveId, Guid classeCibleId, CancellationToken ct)
    {
        var inscription = await InscriptionAsync(contexte, eleveId, ct);
        var eleve = await contexte.Eleves.AsNoTracking().FirstAsync(e => e.Id == eleveId, ct);
        var actuelle = await contexte.Classes.AsNoTracking().FirstAsync(c => c.Id == inscription.ClasseId, ct);
        var cible = await contexte.Classes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == classeCibleId && c.EtablissementId == Ecole, ct)
            ?? throw new DomainException("Cette classe n'existe plus sur ce poste : synchronisez, puis réessayez.");
        if (cible.EstSupprime)
            throw new DomainException($"La classe {cible.Nom} est archivée : choisissez une autre classe.");
        if (cible.AnneeScolaireId != inscription.AnneeScolaireId)
            throw new DomainException($"La classe {cible.Nom} n'est pas de la même année scolaire : un élève change de classe dans son année.");
        var effectif = (await EffectifsAsync(contexte, [cible.Id], ct)).GetValueOrDefault(cible.Id);
        if (cible.Capacite is { } capacite && effectif >= capacite)
            throw new DomainException($"La classe {cible.Nom} est complète ({effectif} / {capacite}) : choisissez une autre classe ou augmentez sa capacité.");

        // Les frais ne descendent que sur le poste d'un compte qui les consulte (TirerChangementsHandler).
        var voitFrais = GardeDroits.Autorise(CodesPermission.EcheancierConsulter);
        var memeNiveau = actuelle.NiveauClasseId == cible.NiveauClasseId && actuelle.TypeEnseignement == cible.TypeEnseignement;
        if (!memeNiveau && !(voitFrais && GardeDroits.Autorise(CodesPermission.EcheancierModifier)))
            throw new DomainException($"La classe {cible.Nom} n'est pas du même niveau que {actuelle.Nom} : les frais de l'élève changent, et ce compte ne gère pas les frais. Demandez à l'administration de faire ce changement.");

        // La matière de chaque note de l'ancienne classe : le bulletin de la nouvelle ne compte que celles que son niveau a (§224, §225).
        var matieresNotes = await (from n in contexte.Notes.AsNoTracking()
                                   join ev in contexte.Evaluations.AsNoTracking() on n.EvaluationId equals ev.Id
                                   where n.EleveId == eleveId && ev.ClasseId == actuelle.Id && !n.EstSupprime && !ev.EstSupprime
                                   select ev.MatiereId).ToListAsync(ct);
        var matieresCible = await contexte.CoefficientsMatiere.AsNoTracking()
            .Where(c => c.EtablissementId == Ecole && c.NiveauClasseId == cible.NiveauClasseId && c.AnneeScolaireId == cible.AnneeScolaireId)
            .Select(c => c.MatiereId).ToListAsync(ct);
        var perdues = matieresNotes.Where(m => !matieresCible.Contains(m)).GroupBy(m => m).ToList();
        var idsPerdues = perdues.Select(p => p.Key).ToList();
        var nomsMatieres = await contexte.Matieres.AsNoTracking().Where(m => idsPerdues.Contains(m.Id)).ToDictionaryAsync(m => m.Id, m => m.Nom, ct);
        var nonComptees = perdues.Select(p => (Matiere: nomsMatieres.GetValueOrDefault(p.Key) ?? "Matière inconnue", Notes: p.Count()))
            .OrderBy(p => p.Matiere).ToList();

        var fraisAnnee = await contexte.Echeanciers
            .Where(f => f.EtablissementId == Ecole && f.EleveId == eleveId && f.AnneeScolaireId == inscription.AnneeScolaireId && !f.EstSupprime)
            .ToListAsync(ct);
        var resteAvant = Reste(fraisAnnee);

        inscription.ChangerClasse(cible.Id, DateTime.UtcNow);

        var aAjuster = new List<string>();
        IReadOnlyList<Echeancier> nouveaux = [];
        if (!memeNiveau)
        {
            aAjuster.AddRange(await RecalculerFraisAsync(contexte, fraisAnnee, cible, ct));
            // Les frais obligatoires du nouveau niveau que l'élève n'a pas encore (même moteur qu'à l'inscription). Même niveau : mêmes tarifs.
            nouveaux = await FacturationAutomatiqueLocale.AppliquerAsync(contexte, Ecole, [inscription], "changement de classe", ct);
        }

        return new ApercuChangementClasse($"{eleve.Prenom} {eleve.Nom}", actuelle.Nom, cible.Nom, memeNiveau, matieresNotes.Count,
            voitFrais ? resteAvant : null, voitFrais ? Reste(fraisAnnee.Concat(nouveaux)) : null, aAjuster, nonComptees);
    }

    /// <summary>Autre niveau : chaque frais actif pas encore payé passe au tarif du nouveau niveau. Rend les frais que le poste ne peut pas
    /// ajuster seul (déjà payés, sans tarif dans le nouveau niveau, réduction plus grande que le nouveau montant).</summary>
    private static async Task<List<string>> RecalculerFraisAsync(GenieSoftLocalDbContext contexte, List<Echeancier> frais, Classe cible, CancellationToken ct)
    {
        var etablissement = await contexte.Etablissements.AsNoTracking().FirstAsync(e => e.Id == Ecole, ct);
        var grilles = await contexte.GrillesTarifaires.AsNoTracking()
            .Where(g => g.EtablissementId == Ecole && !g.EstSupprime && g.NiveauClasseId == cible.NiveauClasseId
                        && g.Secteur == etablissement.Secteur && g.TypeEnseignement == cible.TypeEnseignement)
            .ToListAsync(ct);
        var typeIds = frais.Select(f => f.TypeFraisId).Distinct().ToList();
        var noms = await contexte.TypesFrais.AsNoTracking().Where(t => typeIds.Contains(t.Id)).ToDictionaryAsync(t => t.Id, t => t.Nom, ct);

        var aAjuster = new List<string>();
        foreach (var f in frais.Where(f => f.Etat == EtatEcheancier.Actif))
        {
            var tarif = grilles.FirstOrDefault(g => g.TypeFraisId == f.TypeFraisId && g.PeriodeFraisId == f.PeriodeFraisId)?.Montant;
            if (tarif == f.MontantTotal) continue;
            var nom = noms.GetValueOrDefault(f.TypeFraisId, "Frais");
            if (tarif is not { } montant || f.MontantPaye > 0m || f.MontantReduction > montant || montant != decimal.Truncate(montant))
            {
                var paye = f.MontantPaye <= 0m ? "" : f.MontantPaye >= f.NetDu ? ", déjà payé" : ", déjà payé en partie";
                var raison = tarif is null ? "pas de tarif dans la nouvelle classe"
                    : f.MontantReduction > tarif ? $"réduction plus grande que le nouveau tarif ({Echeancier.Fcfa(tarif.Value)})"
                    : $"nouveau tarif {Echeancier.Fcfa(tarif.Value)}";
                aAjuster.Add($"{nom} : {Echeancier.Fcfa(f.MontantTotal)}{paye}, {raison}");
                continue;
            }

            f.Modifier(montant, f.Echeance, f.MontantReduction, f.MotifReduction, DateTime.UtcNow);
        }

        return aAjuster;
    }

    private static decimal Reste(IEnumerable<Echeancier> frais) => frais.Sum(f => Math.Max(0m, f.NetDu - f.MontantPaye));

    /// <summary>L'inscription de l'élève sur l'année active (suivie : elle sera modifiée).</summary>
    private static async Task<Inscription> InscriptionAsync(GenieSoftLocalDbContext contexte, Guid eleveId, CancellationToken ct)
    {
        var actuelle = (await FacturationAutomatiqueLocale.InscriptionsActuellesAsync(contexte, Ecole, [eleveId], ct)).FirstOrDefault()
            ?? throw new DomainException("Cet élève n'est inscrit dans aucune classe cette année : inscrivez-le d'abord.");
        return contexte.Inscriptions.Local.FirstOrDefault(i => i.Id == actuelle.Id)
            ?? await contexte.Inscriptions.FirstAsync(i => i.Id == actuelle.Id, ct);
    }

    private static async Task<Dictionary<Guid, int>> EffectifsAsync(GenieSoftLocalDbContext contexte, List<Guid> classeIds, CancellationToken ct) =>
        (await (from i in contexte.Inscriptions.AsNoTracking()
                join e in contexte.Eleves.AsNoTracking() on i.EleveId equals e.Id
                where classeIds.Contains(i.ClasseId) && !i.EstSupprime && e.Actif && !e.EstSupprime
                select new { i.ClasseId, i.EleveId }).ToListAsync(ct))
        .DistinctBy(x => (x.ClasseId, x.EleveId))
        .GroupBy(x => x.ClasseId).ToDictionary(g => g.Key, g => g.Count());
}
