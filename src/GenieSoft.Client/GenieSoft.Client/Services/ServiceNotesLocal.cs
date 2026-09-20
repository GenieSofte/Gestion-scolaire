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
}
