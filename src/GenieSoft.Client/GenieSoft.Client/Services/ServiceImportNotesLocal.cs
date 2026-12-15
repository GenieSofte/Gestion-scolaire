using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Client.ViewModels.ImportNotes;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Une note à écrire, avec ce que l'utilisateur a vu à la vérification (<see cref="Attendue"/>) : si la base a changé entre-temps, rien n'est écrit.</summary>
public sealed record NoteAImporter(Guid EvaluationId, Guid EleveId, decimal? Valeur, bool Absent, NoteActuelle? Attendue);

public sealed record ResultatImportNotes(Guid ImportId, int Creees, int Remplacees);

public sealed record ResultatAnnulationNotes(int Remises, IReadOnlyList<string> Gardees);

/// <summary>Travail 20c-20d : import des notes d'une classe. Données du modèle, écriture en UNE transaction (notes, journal des notes, journal
/// d'audit, outbox), et annulation qui remet les anciennes valeurs tant que les évaluations ne sont pas verrouillées. Les moyennes et les rangs
/// sont ceux du moteur existant : l'import n'a aucune règle de calcul à lui.</summary>
public static class ServiceImportNotesLocal
{
    public const string TypeEntite = "ImportNotes";
    public const string MotifImport = "Import";

    /// <summary>Clé de signature des modèles, dérivée de la clé secrète de l'école (null : pas encore synchronisée).</summary>
    public static async Task<byte[]?> CleAsync(CancellationToken ct, Func<GenieSoftLocalDbContext>? ouvrir = null)
    {
        await using var contexte = (ouvrir ?? GenieSoftLocalDbContext.OuvrirBaseParDefaut)();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var cle = await contexte.Etablissements.AsNoTracking().Where(e => e.Id == etablissementId).Select(e => e.CleVerificationCarte).FirstOrDefaultAsync(ct);
        return SignatureImportNotes.Cle(cle);
    }

    /// <summary>Les élèves, les évaluations et les notes d'une classe pour une période. <paramref name="matieres"/> null : toutes les matières qui ont
    /// des évaluations. Un enseignant ne reçoit que ses matières dans cette classe.</summary>
    public static async Task<DonneesImportNotes> ChargerAsync(Guid classeId, Guid periodeId, IReadOnlyCollection<Guid>? matieres, CancellationToken ct,
        Func<GenieSoftLocalDbContext>? ouvrir = null)
    {
        await using var contexte = (ouvrir ?? GenieSoftLocalDbContext.OuvrirBaseParDefaut)();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var classe = await contexte.Classes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == classeId && c.EtablissementId == etablissementId && !c.EstSupprime, ct)
            ?? throw new DomainException("Cette classe n'existe plus.");
        var periode = await contexte.PeriodesNotation.AsNoTracking().FirstOrDefaultAsync(p => p.Id == periodeId && p.EtablissementId == etablissementId, ct)
            ?? throw new DomainException("Cette période n'existe plus.");
        await PerimetreSession.ExigerClasseAsync(contexte, classeId, ct);
        var perimetre = await PerimetreSession.ObtenirAsync(contexte, ct);

        var evaluations = (await contexte.Evaluations.AsNoTracking()
                .Where(e => e.EtablissementId == etablissementId && e.ClasseId == classeId && e.PeriodeId == periodeId && !e.EstSupprime && !e.Annulee)
                .ToListAsync(ct))
            .Where(e => (matieres is null || matieres.Contains(e.MatiereId)) && (perimetre is null || perimetre.PeutNoter(classeId, e.MatiereId)))
            .OrderBy(e => e.DateEvaluation).ThenBy(e => e.Nom, StringComparer.OrdinalIgnoreCase).ToList();
        var idsMatieres = evaluations.Select(e => e.MatiereId).Distinct().ToList();
        var nomsMatieres = await contexte.Matieres.AsNoTracking().Where(m => idsMatieres.Contains(m.Id)).ToDictionaryAsync(m => m.Id, m => m.Nom, ct);

        var listeMatieres = evaluations.GroupBy(e => e.MatiereId)
            .Select(g => new MatiereImport(g.Key, nomsMatieres.GetValueOrDefault(g.Key, "Matière"), g.Select(e => new EvaluationImport(e.Id, e.Nom,
                e.NoteMaximale ?? ReglesNote.BaremeParDefaut,
                periode.Cloturee ? $"« {e.Nom} » : la période {periode.Nom} est clôturée."
                : e.Statut == StatutEvaluation.Validee ? $"« {e.Nom} » est verrouillée : rouvrez-la dans la saisie pour la modifier." : null)).ToList()))
            .OrderBy(m => m.Nom, StringComparer.OrdinalIgnoreCase).ToList();

        var idsEleves = await contexte.Inscriptions.AsNoTracking().Where(i => i.ClasseId == classeId && !i.EstSupprime).Select(i => i.EleveId).Distinct().ToListAsync(ct);
        var eleves = await contexte.Eleves.AsNoTracking().Where(e => idsEleves.Contains(e.Id) && !e.EstSupprime)
            .Select(e => new EleveImport(e.Id, e.NumeroMatricule ?? "", e.Nom, e.Prenom)).ToListAsync(ct);

        var idsEvaluations = evaluations.Select(e => e.Id).ToList();
        var notes = (await contexte.Notes.AsNoTracking().Where(n => idsEvaluations.Contains(n.EvaluationId) && !n.EstSupprime).ToListAsync(ct))
            .GroupBy(n => (n.EvaluationId, n.EleveId))
            .ToDictionary(g => g.Key, g => { var n = g.First(); return new NoteActuelle(n.Valeur, n.Absent, n.Neutralisee); });

        return new DonneesImportNotes(etablissementId, classeId, classe.Nom, periodeId, periode.Nom, listeMatieres, eleves, notes);
    }

    public static async Task<ResultatImportNotes> ImporterAsync(Guid classeId, Guid periodeId, IReadOnlyList<NoteAImporter> notes, string nomFichier, string empreinte,
        int ignorees, CancellationToken ct, Func<GenieSoftLocalDbContext>? ouvrir = null)
    {
        GardeDroits.Exiger(CodesPermission.NoteCreer, GardeDroits.MessageRefus("importer des notes"));
        if (notes.Any(n => n.Attendue is not null && ReglesNote.Etat(n.Attendue.Valeur, n.Attendue.Absent) != EtatNote.NonNote))
            GardeDroits.Exiger(CodesPermission.NoteModifier, GardeDroits.MessageRefus("remplacer des notes"));
        var par = SessionUtilisateur.UtilisateurId ?? throw new DomainException("Aucun utilisateur connecté : impossible d'importer.");
        if (notes.Count == 0) throw new DomainException("Aucune note à enregistrer.");
        if (notes.GroupBy(n => (n.EvaluationId, n.EleveId)).Any(g => g.Count() > 1)) throw new DomainException("Une même note apparaît deux fois : revérifiez le fichier.");

        await using var contexte = (ouvrir ?? GenieSoftLocalDbContext.OuvrirBaseParDefaut)();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var periode = await contexte.PeriodesNotation.AsNoTracking().FirstOrDefaultAsync(p => p.Id == periodeId && p.EtablissementId == etablissementId, ct)
            ?? throw new DomainException("Cette période n'existe plus.");
        if (periode.Cloturee) throw new DomainException($"La période {periode.Nom} est clôturée : ses notes ne se modifient plus.");

        var idsEvaluations = notes.Select(n => n.EvaluationId).Distinct().ToList();
        var evaluations = await contexte.Evaluations.Where(e => e.EtablissementId == etablissementId && idsEvaluations.Contains(e.Id) && !e.EstSupprime).ToDictionaryAsync(e => e.Id, ct);
        if (evaluations.Count != idsEvaluations.Count || evaluations.Values.Any(e => e.ClasseId != classeId || e.PeriodeId != periodeId))
            throw new DomainException("Une évaluation du fichier n'existe plus ou n'est pas de cette classe : déposez de nouveau le fichier.");
        // Droits revérifiés au moment d'écrire, pas seulement à l'ouverture de la fenêtre.
        foreach (var e in evaluations.Values)
        {
            await PerimetreSession.ExigerCoursAsync(contexte, e.ClasseId, e.MatiereId, ct);
            if (ReglesNote.ErreurEvaluationModifiable(e.Statut, e.Nom, e.Annulee) is { } verrou) throw new DomainException(verrou + " Déposez de nouveau le fichier.");
        }

        var idsEleves = notes.Select(n => n.EleveId).Distinct().ToList();
        var inscrits = (await contexte.Inscriptions.AsNoTracking().Where(i => i.ClasseId == classeId && !i.EstSupprime && idsEleves.Contains(i.EleveId))
            .Select(i => i.EleveId).ToListAsync(ct)).ToHashSet();
        if (idsEleves.Any(id => !inscrits.Contains(id))) throw new DomainException("Un élève du fichier n'est plus dans cette classe : déposez de nouveau le fichier.");

        var existantes = (await contexte.Notes.Where(n => idsEvaluations.Contains(n.EvaluationId) && idsEleves.Contains(n.EleveId) && !n.EstSupprime).ToListAsync(ct))
            .GroupBy(n => (n.EvaluationId, n.EleveId)).ToDictionary(g => g.Key, g => g.First());

        var maintenant = DateTime.UtcNow;
        var changements = new List<Dictionary<string, object?>>();
        var (creees, remplacees) = (0, 0);
        foreach (var item in notes)
        {
            ReglesNote.Valider(item.Valeur, item.Absent, evaluations[item.EvaluationId].NoteMaximale).LeverSiInvalide();
            existantes.TryGetValue((item.EvaluationId, item.EleveId), out var note);
            var vue = note is null ? null : new NoteActuelle(note.Valeur, note.Absent, note.Neutralisee);
            if (!Pareil(vue, item.Attendue))
                throw new DomainException("Des notes ont été modifiées depuis la vérification : déposez de nouveau le fichier pour voir les valeurs actuelles.");
            if (ReglesNote.ActionJournal(note is not null, note?.Valeur, note?.Absent ?? false, item.Valeur, item.Absent) is null) continue;

            if (note is null)
            {
                note = new Note(etablissementId, item.EvaluationId, item.EleveId, item.Valeur, item.Absent, par);
                contexte.Notes.Add(note);
                ServiceNotesLocal.Consigner(contexte, etablissementId, note.Id, false, null, false, item.Valeur, item.Absent, par, maintenant, MotifImport);
                creees++;
                changements.Add(Changement(note.Id, null, false, item));
                continue;
            }

            var (ancienneValeur, ancienAbsent) = (note.Valeur, note.Absent);
            note.Modifier(item.Valeur, item.Absent, par, maintenant);
            ServiceNotesLocal.Consigner(contexte, etablissementId, note.Id, true, ancienneValeur, ancienAbsent, item.Valeur, item.Absent, par, maintenant, MotifImport);
            if (ReglesNote.Etat(ancienneValeur, ancienAbsent) == EtatNote.NonNote) creees++; else remplacees++;
            changements.Add(Changement(note.Id, ancienneValeur, ancienAbsent, item));
        }
        if (changements.Count == 0) throw new DomainException("Aucune note ne change : le fichier est identique à ce qui est déjà enregistré.");

        var importId = Guid.NewGuid();
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, TypeEntite, importId, new Dictionary<string, object?>
        {
            ["ClasseId"] = classeId,
            ["PeriodeId"] = periodeId,
            ["Fichier"] = nomFichier,
            ["Empreinte"] = empreinte,
            ["Creees"] = creees,
            ["Remplacees"] = remplacees,
            ["Ignorees"] = ignorees,
            ["Changements"] = changements,
        }, module: ModulesAudit.Notes);
        await contexte.SaveChangesAsync(ct);
        return new ResultatImportNotes(importId, creees, remplacees);
    }

    private static Dictionary<string, object?> Changement(Guid noteId, decimal? ancienneValeur, bool ancienAbsent, NoteAImporter item) => new()
    {
        ["Note"] = noteId, ["AncienneValeur"] = ancienneValeur, ["AncienAbsent"] = ancienAbsent,
        ["NouvelleValeur"] = item.Valeur, ["NouvelAbsent"] = item.Absent,
    };

    private static bool Pareil(NoteActuelle? a, NoteActuelle? b) =>
        a?.Valeur == b?.Valeur && (a?.Absent ?? false) == (b?.Absent ?? false) && (a?.Neutralisee ?? false) == (b?.Neutralisee ?? false);

    /// <summary>Remet chaque note touchée par l'import à sa valeur d'avant (une note créée redevient « non noté »). Refusé si une évaluation est
    /// verrouillée depuis. Une note changée après l'import (ou neutralisée) est gardée telle quelle et listée.</summary>
    public static async Task<ResultatAnnulationNotes> AnnulerAsync(Guid importId, CancellationToken ct, Func<GenieSoftLocalDbContext>? ouvrir = null)
    {
        GardeDroits.Exiger(CodesPermission.NoteModifier, GardeDroits.MessageRefus("annuler un import de notes"));
        var par = SessionUtilisateur.UtilisateurId ?? throw new DomainException("Aucun utilisateur connecté.");
        await using var contexte = (ouvrir ?? GenieSoftLocalDbContext.OuvrirBaseParDefaut)();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var journal = await contexte.JournauxAudit.AsNoTracking()
            .FirstOrDefaultAsync(j => j.TypeEntite == TypeEntite && j.EntiteId == importId && j.Action == ActionsAudit.Creation, ct)
            ?? throw new DomainException("Cet import est introuvable sur ce poste.");
        if (await contexte.JournauxAudit.AnyAsync(j => j.TypeEntite == TypeEntite && j.EntiteId == importId && j.Action == ActionsAudit.Annulation, ct))
            throw new DomainException("Cet import a déjà été annulé.");

        var changements = JsonDocument.Parse(journal.NouvellesValeurs ?? "{}").RootElement.GetProperty("Changements").EnumerateArray()
            .Select(c => (Note: c.GetProperty("Note").GetGuid(), AncienneValeur: Nombre(c.GetProperty("AncienneValeur")), AncienAbsent: c.GetProperty("AncienAbsent").GetBoolean(),
                NouvelleValeur: Nombre(c.GetProperty("NouvelleValeur")), NouvelAbsent: c.GetProperty("NouvelAbsent").GetBoolean()))
            .ToList();
        var ids = changements.Select(c => c.Note).ToList();
        var notes = await contexte.Notes.Where(n => ids.Contains(n.Id) && n.EtablissementId == etablissementId).ToDictionaryAsync(n => n.Id, ct);
        var idsEvaluations = notes.Values.Select(n => n.EvaluationId).Distinct().ToList();
        var evaluations = await contexte.Evaluations.AsNoTracking().Where(e => idsEvaluations.Contains(e.Id)).ToDictionaryAsync(e => e.Id, ct);
        foreach (var e in evaluations.Values)
        {
            await PerimetreSession.ExigerCoursAsync(contexte, e.ClasseId, e.MatiereId, ct);
            if (ReglesNote.ErreurEvaluationModifiable(e.Statut, e.Nom, e.Annulee) is { } verrou)
                throw new DomainException(verrou + " L'import ne peut plus être annulé.");
        }
        var idsEleves = notes.Values.Select(n => n.EleveId).Distinct().ToList();
        var nomsEleves = await contexte.Eleves.AsNoTracking().Where(e => idsEleves.Contains(e.Id)).ToDictionaryAsync(e => e.Id, e => $"{e.Nom} {e.Prenom}", ct);

        var maintenant = DateTime.UtcNow;
        var gardees = new List<string>();
        var remises = 0;
        foreach (var c in changements)
        {
            if (!notes.TryGetValue(c.Note, out var note) || note.EstSupprime) continue;
            var nom = $"{nomsEleves.GetValueOrDefault(note.EleveId, "Un élève")} · {(evaluations.TryGetValue(note.EvaluationId, out var ev) ? ev.Nom : "")}";
            if (note.Neutralisee) { gardees.Add($"{nom} : note neutralisée depuis"); continue; }
            if (note.Valeur != c.NouvelleValeur || note.Absent != c.NouvelAbsent) { gardees.Add($"{nom} : modifiée depuis l'import"); continue; }
            note.Modifier(c.AncienneValeur, c.AncienAbsent, par, maintenant);
            ServiceNotesLocal.Consigner(contexte, etablissementId, note.Id, true, c.NouvelleValeur, c.NouvelAbsent, c.AncienneValeur, c.AncienAbsent, par, maintenant,
                "Annulation d'import");
            remises++;
        }

        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Annulation, TypeEntite, importId,
            new Dictionary<string, object?> { ["Remises"] = remises, ["Gardees"] = gardees.Count }, module: ModulesAudit.Notes);
        await contexte.SaveChangesAsync(ct);
        return new ResultatAnnulationNotes(remises, gardees);
    }

    private static decimal? Nombre(JsonElement e) => e.ValueKind == JsonValueKind.Null ? null : e.GetDecimal();
}
