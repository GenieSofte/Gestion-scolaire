using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'INoteRepository.</summary>
public sealed class ServiceNotesLocal : INoteRepository
{
    public async Task<IReadOnlyList<NoteApiDto>> ObtenirNotesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalNoteRepository(contexte);
        var notes = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return notes.Select(n => new NoteApiDto(n.Id, n.EvaluationId, n.EleveId, n.Valeur, n.Absent)).ToList();
    }

    public async Task<Guid> CreerNoteAsync(CreerNoteApiRequest requete, CancellationToken ct)
    {
        var creePar = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté — impossible de créer la note.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalNoteRepository(contexte);
        var note = new Note(ConfigurationClient.Actuelle.EtablissementId, requete.EvaluationId, requete.EleveId, requete.Valeur, requete.Absent, creePar);

        repository.Ajouter(note);
        await contexte.SaveChangesAsync(ct);

        return note.Id;
    }

    public async Task ModifierNoteAsync(Guid id, ModifierNoteApiRequest requete, CancellationToken ct)
    {
        var modifiePar = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté — impossible de modifier la note.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalNoteRepository(contexte);
        var note = await repository.ObtenirParIdAsync(id, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Note introuvable.");

        note.Modifier(requete.NouvelleValeur, requete.Absent, modifiePar, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Enregistre plusieurs notes en une seule opération (grille de saisie) — crée
    /// celles qui n'existent pas encore, modifie celles qui existent déjà. Même politique que
    /// EnregistrerNotesLotHandler côté serveur (find-or-create par couple évaluation/élève).</summary>
    public async Task EnregistrerNotesLotAsync(IReadOnlyList<NoteLotItemApiRequest> notes, CancellationToken ct)
    {
        var enregistrePar = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté — impossible d'enregistrer les notes.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalNoteRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var notesExistantes = (await repository.ObtenirToutesAsync(etablissementId, ct))
            .ToDictionary(n => (n.EvaluationId, n.EleveId));

        var maintenant = DateTime.UtcNow;
        foreach (var item in notes)
        {
            if (notesExistantes.TryGetValue((item.EvaluationId, item.EleveId), out var note))
            {
                note.Modifier(item.Valeur, item.Absent, enregistrePar, maintenant);
            }
            else
            {
                repository.Ajouter(new Note(etablissementId, item.EvaluationId, item.EleveId, item.Valeur, item.Absent, enregistrePar));
            }
        }

        await contexte.SaveChangesAsync(ct);
    }
}
