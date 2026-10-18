using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IHistoriqueNotesRepository (RAPPORT.md §110, lot 1F). Lit le journal des notes (écrit par ServiceNotesLocal et, côté serveur, par les handlers) et résout les auteurs
/// depuis les comptes du poste. Une entrée dont l'auteur est inconnu de ce poste (compte pas encore synchronisé) s'affiche « Utilisateur inconnu », jamais un identifiant.</summary>
public sealed class ServiceHistoriqueNotesLocal : IHistoriqueNotesRepository
{
    public async Task<IReadOnlyList<EntreeHistoriqueNote>> ObtenirHistoriqueAsync(Guid evaluationId, Guid? eleveId, int limite, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var notes = await contexte.Notes
            .Where(n => n.EtablissementId == etablissementId && n.EvaluationId == evaluationId && (eleveId == null || n.EleveId == eleveId))
            .Select(n => new { n.Id, n.EleveId })
            .ToListAsync(ct);
        if (notes.Count == 0)
        {
            return [];
        }

        var eleveParNote = notes.ToDictionary(n => n.Id, n => n.EleveId);
        var idsNotes = eleveParNote.Keys.ToList();

        var entrees = (await contexte.JournalAuditNotes
                .Where(j => j.EtablissementId == etablissementId && idsNotes.Contains(j.NoteId))
                .ToListAsync(ct))
            .OrderByDescending(j => j.DateCreation)
            .Take(Math.Max(1, limite))
            .ToList();

        var idsAuteurs = entrees.Select(j => j.EffectuePar).Distinct().ToList();
        var auteurs = await contexte.Utilisateurs
            .Where(u => u.EtablissementId == etablissementId && idsAuteurs.Contains(u.Id))
            .Select(u => new { u.Id, u.NomComplet })
            .ToDictionaryAsync(u => u.Id, u => u.NomComplet, ct);

        return entrees
            .Select(j => new EntreeHistoriqueNote(
                j.NoteId, eleveParNote[j.NoteId], j.Action, j.AncienneValeur, j.NouvelleValeur, j.Motif, j.EffectuePar,
                auteurs.TryGetValue(j.EffectuePar, out var nom) && !string.IsNullOrWhiteSpace(nom) ? nom : "Utilisateur inconnu",
                j.DateCreation))
            .ToList();
    }
}
