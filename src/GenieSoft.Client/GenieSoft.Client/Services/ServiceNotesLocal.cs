using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'INoteRepository. RAPPORT.md §109/§110 (lot 1C-1D-1F) : jusqu'ici cette voie — la voie NORMALE, hors ligne comme en ligne — ne contrôlait RIEN (ni droit, ni barème,
/// ni « évaluation validée = notes figées », ni cohérence absent/valeur) et n'écrivait aucun historique ; les règles n'existaient que dans les handlers serveur. Désormais elle applique les MÊMES règles du Domaine
/// (<see cref="ReglesNote"/>), exige le droit de saisie, et écrit le journal des notes (<see cref="JournalAuditNotes"/>) dans la même sauvegarde que la note : tout ou rien.</summary>
public sealed class ServiceNotesLocal : INoteRepository
{
    private const string MotifSaisie = "Saisie";

    public async Task<IReadOnlyList<NoteApiDto>> ObtenirNotesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalNoteRepository(contexte);
        var notes = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);
        if (await PerimetreSession.ObtenirAsync(contexte, ct) is { } perimetre)
        {
            var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
            var miennes = (await contexte.Evaluations.AsNoTracking().Where(e => e.EtablissementId == etablissementId).ToListAsync(ct))
                .Where(e => perimetre.PeutNoter(e.ClasseId, e.MatiereId)).Select(e => e.Id).ToHashSet();
            notes = notes.Where(n => miennes.Contains(n.EvaluationId)).ToList();
        }

        return notes.Select(n => new NoteApiDto(n.Id, n.EvaluationId, n.EleveId, n.Valeur, n.Absent, n.Neutralisee, n.MotifNeutralisation)).ToList();
    }

    public async Task<Guid> CreerNoteAsync(CreerNoteApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.NoteCreer, GardeDroits.MessageRefus("saisir une note"));
        var creePar = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté — impossible de créer la note.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var evaluation = await contexte.Evaluations.SingleOrDefaultAsync(e => e.Id == requete.EvaluationId && e.EtablissementId == etablissementId, ct)
            ?? throw new DomainException("Évaluation introuvable.");

        await PerimetreSession.ExigerCoursAsync(contexte, evaluation.ClasseId, evaluation.MatiereId, ct);
        ExigerEvaluationModifiable(evaluation);
        ReglesNote.Valider(requete.Valeur, requete.Absent, evaluation.NoteMaximale).LeverSiInvalide();

        var note = new Note(etablissementId, requete.EvaluationId, requete.EleveId, requete.Valeur, requete.Absent, creePar);
        contexte.Notes.Add(note);
        Consigner(contexte, etablissementId, note.Id, existait: false, null, false, requete.Valeur, requete.Absent, creePar, DateTime.UtcNow, MotifSaisie);
        await contexte.SaveChangesAsync(ct);

        return note.Id;
    }

    public async Task ModifierNoteAsync(Guid id, ModifierNoteApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.NoteModifier, GardeDroits.MessageRefus("modifier une note"));
        var modifiePar = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté — impossible de modifier la note.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var note = await contexte.Notes.SingleOrDefaultAsync(n => n.Id == id && n.EtablissementId == etablissementId, ct)
            ?? throw new DomainException("Note introuvable.");
        var evaluation = await contexte.Evaluations.SingleOrDefaultAsync(e => e.Id == note.EvaluationId && e.EtablissementId == etablissementId, ct)
            ?? throw new DomainException("Évaluation introuvable.");

        await PerimetreSession.ExigerCoursAsync(contexte, evaluation.ClasseId, evaluation.MatiereId, ct);
        ExigerEvaluationModifiable(evaluation);
        ReglesNote.Valider(requete.NouvelleValeur, requete.Absent, evaluation.NoteMaximale).LeverSiInvalide();

        var (ancienneValeur, ancienAbsent) = (note.Valeur, note.Absent);
        var maintenant = DateTime.UtcNow;
        note.Modifier(requete.NouvelleValeur, requete.Absent, modifiePar, maintenant);
        Consigner(contexte, etablissementId, note.Id, existait: true, ancienneValeur, ancienAbsent, requete.NouvelleValeur, requete.Absent, modifiePar, maintenant, requete.Motif);
        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Enregistre plusieurs notes en une seule opération (grille de saisie) — même politique que EnregistrerNotesLotHandler côté serveur : droit de saisie, évaluations existantes et non verrouillées,
    /// notes dans le barème, puis création de ce qui n'existe pas et modification de ce qui existe, <b>seulement quand quelque chose change</b> (une cellule vide ne crée plus de ligne, une valeur inchangée n'est plus
    /// re-datée donc plus re-poussée à la synchronisation). Chaque changement réel est consigné dans le journal des notes, dans la même sauvegarde : tout ou rien.</summary>
    public async Task EnregistrerNotesLotAsync(IReadOnlyList<NoteLotItemApiRequest> notes, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.NoteCreer, GardeDroits.MessageRefus("saisir des notes"));
        var enregistrePar = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté — impossible d'enregistrer les notes.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var idsEvaluations = notes.Select(n => n.EvaluationId).Distinct().ToList();
        var evaluations = await contexte.Evaluations
            .Where(e => e.EtablissementId == etablissementId && idsEvaluations.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id, ct);
        if (idsEvaluations.Any(id => !evaluations.ContainsKey(id)))
        {
            throw new DomainException("Évaluation introuvable.");
        }

        foreach (var e in evaluations.Values) await PerimetreSession.ExigerCoursAsync(contexte, e.ClasseId, e.MatiereId, ct);

        var verrouillees = evaluations.Values.Select(e => ReglesNote.ErreurEvaluationModifiable(e.Statut, e.Nom, e.Annulee)).FirstOrDefault(m => m is not null);
        if (verrouillees is not null)
        {
            throw new DomainException(verrouillees);
        }

        var erreur = notes
            .Select(n => ReglesNote.Valider(n.Valeur, n.Absent, evaluations[n.EvaluationId].NoteMaximale).Erreur(ReglesNote.ChampValeur))
            .FirstOrDefault(m => m is not null);
        if (erreur is not null)
        {
            throw new DomainException(erreur);
        }

        var idsEleves = notes.Select(n => n.EleveId).Distinct().ToList();
        var elevesConnus = await contexte.Eleves.Where(e => e.EtablissementId == etablissementId && idsEleves.Contains(e.Id)).Select(e => e.Id).ToListAsync(ct);
        if (idsEleves.Count != elevesConnus.Count)
        {
            throw new DomainException("Élève introuvable.");
        }

        var notesExistantes = (await contexte.Notes
                .Where(n => n.EtablissementId == etablissementId && idsEvaluations.Contains(n.EvaluationId))
                .ToListAsync(ct))
            .ToDictionary(n => (n.EvaluationId, n.EleveId));

        var maintenant = DateTime.UtcNow;
        foreach (var item in notes)
        {
            var existe = notesExistantes.TryGetValue((item.EvaluationId, item.EleveId), out var note);
            if (ReglesNote.ActionJournal(existe, note?.Valeur, note?.Absent ?? false, item.Valeur, item.Absent) is null)
            {
                continue;
            }

            if (existe)
            {
                var (ancienneValeur, ancienAbsent) = (note!.Valeur, note.Absent);
                note.Modifier(item.Valeur, item.Absent, enregistrePar, maintenant);
                Consigner(contexte, etablissementId, note.Id, true, ancienneValeur, ancienAbsent, item.Valeur, item.Absent, enregistrePar, maintenant, MotifSaisie);
            }
            else
            {
                var nouvelle = new Note(etablissementId, item.EvaluationId, item.EleveId, item.Valeur, item.Absent, enregistrePar);
                contexte.Notes.Add(nouvelle);
                Consigner(contexte, etablissementId, nouvelle.Id, false, null, false, item.Valeur, item.Absent, enregistrePar, maintenant, MotifSaisie);
            }
        }

        await contexte.SaveChangesAsync(ct);
    }

    private static void ExigerEvaluationModifiable(Evaluation evaluation)
    {
        if (ReglesNote.ErreurEvaluationModifiable(evaluation.Statut, evaluation.Nom, evaluation.Annulee) is { } message)
        {
            throw new DomainException(message);
        }
    }

    /// <summary>Écrit l'entrée du journal des notes si l'état change réellement (voir <see cref="ReglesNote.ActionJournal"/>).</summary>
    internal static void Consigner(
        GenieSoftLocalDbContext contexte, Guid etablissementId, Guid noteId, bool existait,
        decimal? ancienneValeur, bool ancienAbsent, decimal? nouvelleValeur, bool nouvelAbsent, Guid parQui, DateTime maintenant, string? motif)
    {
        var action = ReglesNote.ActionJournal(existait, ancienneValeur, ancienAbsent, nouvelleValeur, nouvelAbsent);
        if (action is null)
        {
            return;
        }

        contexte.JournalAuditNotes.Add(new JournalAuditNotes(etablissementId, noteId, action, parQui, maintenant, ancienneValeur, nouvelleValeur, motif));
    }
}
