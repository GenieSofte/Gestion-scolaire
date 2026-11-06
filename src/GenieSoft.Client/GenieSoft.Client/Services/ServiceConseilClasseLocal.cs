using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'<see cref="IConseilClasseRepository"/> (RAPPORT.md §121). Chaque enregistrement ne touche que les lignes qui
/// changent, écrit une entrée du Journal d'audit par ligne créée ou modifiée (avant → après, champs modifiés seulement) et le tout dans une seule sauvegarde :
/// un échec n'enregistre rien. Droits : le conseil de classe demande de pouvoir générer les bulletins (la direction) ; une appréciation de matière, de pouvoir
/// saisir des notes (l'enseignant). La restriction d'un enseignant à ses propres matières n'existe pas encore (lot 5 du §114.9, lien compte ↔ enseignant).</summary>
public sealed class ServiceConseilClasseLocal : IConseilClasseRepository
{
    public async Task<IReadOnlyList<DecisionConseilApiDto>> ObtenirDecisionsAsync(Guid classeId, Guid periodeId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var lignes = await contexte.DecisionsConseilClasse.AsNoTracking()
            .Where(d => d.EtablissementId == etablissementId && d.ClasseId == classeId && d.PeriodeId == periodeId && !d.EstSupprime)
            .ToListAsync(ct);

        return lignes
            .GroupBy(d => d.EleveId)
            .Select(g => g.OrderByDescending(Recence).First())
            .Select(d => new DecisionConseilApiDto(
                d.Id, d.EleveId, d.ClasseId, d.PeriodeId, d.Conduite, d.Travail, d.Distinction, d.Decision, d.AppreciationGenerale, d.MotifEcart,
                d.NoteConduite, d.MotifConduite))
            .ToList();
    }

    public async Task<IReadOnlyList<AppreciationMatiereApiDto>> ObtenirAppreciationsAsync(Guid periodeId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var lignes = await contexte.AppreciationsMatiere.AsNoTracking()
            .Where(a => a.EtablissementId == etablissementId && a.PeriodeId == periodeId && !a.EstSupprime)
            .ToListAsync(ct);

        return lignes
            .GroupBy(a => (a.EleveId, a.MatiereId))
            .Select(g => g.OrderByDescending(Recence).First())
            .Select(a => new AppreciationMatiereApiDto(a.Id, a.EleveId, a.MatiereId, a.PeriodeId, a.Texte))
            .ToList();
    }

    public async Task EnregistrerDecisionsAsync(Guid classeId, Guid periodeId, IReadOnlyList<DecisionConseilSaisie> decisions, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.BulletinGenerer, GardeDroits.MessageRefus("enregistrer le conseil de classe"));
        var par = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté — impossible d'enregistrer le conseil de classe.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        if (!await contexte.Classes.AnyAsync(c => c.Id == classeId && c.EtablissementId == etablissementId, ct))
            throw new DomainException("Classe introuvable.");
        if (!await contexte.PeriodesNotation.AnyAsync(p => p.Id == periodeId && p.EtablissementId == etablissementId, ct))
            throw new DomainException("Période introuvable.");
        var defautConduite = (await contexte.Etablissements.AsNoTracking().FirstOrDefaultAsync(e => e.Id == etablissementId, ct))?.NoteConduiteParDefaut;

        var inscrits = (await contexte.Inscriptions.AsNoTracking()
                .Where(i => i.EtablissementId == etablissementId && i.ClasseId == classeId && !i.EstSupprime)
                .Select(i => i.EleveId)
                .ToListAsync(ct))
            .ToHashSet();
        var existantes = (await contexte.DecisionsConseilClasse
                .Where(d => d.EtablissementId == etablissementId && d.ClasseId == classeId && d.PeriodeId == periodeId && !d.EstSupprime)
                .ToListAsync(ct))
            .GroupBy(d => d.EleveId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(Recence).First());

        var maintenant = DateTime.UtcNow;
        foreach (var saisie in decisions)
        {
            if (!inscrits.Contains(saisie.EleveId))
                throw new DomainException("Cet élève n'est pas inscrit dans cette classe.");

            if (existantes.TryGetValue(saisie.EleveId, out var decision))
            {
                var avant = Champs(decision.Conduite, decision.Travail, decision.Distinction, decision.Decision, decision.AppreciationGenerale, decision.MotifEcart, decision.NoteConduite, decision.MotifConduite);
                decision.Enregistrer(saisie.Conduite, saisie.Travail, saisie.Distinction, saisie.Decision, saisie.AppreciationGenerale, saisie.MotifEcart, par, maintenant,
                    saisie.NoteConduite, saisie.MotifConduite, defautConduite);
                var apres = Champs(decision.Conduite, decision.Travail, decision.Distinction, decision.Decision, decision.AppreciationGenerale, decision.MotifEcart, decision.NoteConduite, decision.MotifConduite);
                var (anciennes, nouvelles) = Differences(avant, apres);
                if (nouvelles.Count == 0)
                    continue;

                JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(DecisionConseilClasse), decision.Id, nouvelles, anciennes, ModulesAudit.Notes);
            }
            else
            {
                decision = new DecisionConseilClasse(
                    etablissementId, saisie.EleveId, classeId, periodeId,
                    saisie.Conduite, saisie.Travail, saisie.Distinction, saisie.Decision, saisie.AppreciationGenerale, saisie.MotifEcart, par,
                    saisie.NoteConduite, saisie.MotifConduite, defautConduite);
                contexte.DecisionsConseilClasse.Add(decision);
                var (_, nouvelles) = Differences(
                    Champs(null, null, null, null, null, null, null, null),
                    Champs(decision.Conduite, decision.Travail, decision.Distinction, decision.Decision, decision.AppreciationGenerale, decision.MotifEcart, decision.NoteConduite, decision.MotifConduite));
                nouvelles["Eleve"] = saisie.EleveId;
                nouvelles["Classe"] = classeId;
                nouvelles["Periode"] = periodeId;
                JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(DecisionConseilClasse), decision.Id, nouvelles, null, ModulesAudit.Notes);
            }
        }

        await contexte.SaveChangesAsync(ct);
    }

    public async Task EnregistrerAppreciationsAsync(Guid matiereId, Guid periodeId, IReadOnlyList<AppreciationSaisie> appreciations, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.NoteCreer, GardeDroits.MessageRefus("enregistrer des appréciations"));
        var par = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté — impossible d'enregistrer les appréciations.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        if (!await contexte.Matieres.AnyAsync(m => m.Id == matiereId && m.EtablissementId == etablissementId, ct))
            throw new DomainException("Matière introuvable.");
        if (!await contexte.PeriodesNotation.AnyAsync(p => p.Id == periodeId && p.EtablissementId == etablissementId, ct))
            throw new DomainException("Période introuvable.");

        var existantes = (await contexte.AppreciationsMatiere
                .Where(a => a.EtablissementId == etablissementId && a.MatiereId == matiereId && a.PeriodeId == periodeId && !a.EstSupprime)
                .ToListAsync(ct))
            .GroupBy(a => a.EleveId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(Recence).First());

        var maintenant = DateTime.UtcNow;
        foreach (var saisie in appreciations)
        {
            var texte = TexteNormalise.Nettoyer(saisie.Texte);
            if (existantes.TryGetValue(saisie.EleveId, out var appreciation))
            {
                if (appreciation.Texte == texte)
                    continue;

                var ancien = appreciation.Texte;
                appreciation.Modifier(texte, par, maintenant);
                JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(AppreciationMatiere), appreciation.Id,
                    new Dictionary<string, object?> { ["Texte"] = texte, ["Eleve"] = saisie.EleveId, ["Matiere"] = matiereId },
                    new Dictionary<string, object?> { ["Texte"] = ancien }, ModulesAudit.Notes);
            }
            else if (texte.Length > 0)
            {
                appreciation = new AppreciationMatiere(etablissementId, saisie.EleveId, matiereId, periodeId, texte, par);
                contexte.AppreciationsMatiere.Add(appreciation);
                JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(AppreciationMatiere), appreciation.Id,
                    new Dictionary<string, object?> { ["Texte"] = texte, ["Eleve"] = saisie.EleveId, ["Matiere"] = matiereId, ["Periode"] = periodeId },
                    null, ModulesAudit.Notes);
            }
        }

        await contexte.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> CompterSanctionsAsync(Guid classeId, Guid periodeId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var periode = await contexte.PeriodesNotation.AsNoTracking().FirstOrDefaultAsync(p => p.Id == periodeId && p.EtablissementId == etablissementId, ct);
        if (periode is null)
            return new Dictionary<Guid, int>();

        var inscrits = (await contexte.Inscriptions.AsNoTracking()
                .Where(i => i.EtablissementId == etablissementId && i.ClasseId == classeId && !i.EstSupprime)
                .Select(i => i.EleveId)
                .ToListAsync(ct))
            .ToHashSet();
        var sanctions = await contexte.Sanctions.AsNoTracking()
            .Where(s => s.EtablissementId == etablissementId && !s.EstSupprime && s.Statut != StatutSanction.Annulee)
            .Select(s => new { s.EleveId, Date = s.DateDebut ?? s.DateCreation })
            .ToListAsync(ct);

        return sanctions
            .Where(s => inscrits.Contains(s.EleveId) && s.Date.Date >= periode.DateDebut.Date && s.Date.Date <= periode.DateFin.Date)
            .GroupBy(s => s.EleveId)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    private static DateTime Recence(EntiteBase entite) => entite.DateModification ?? entite.DateCreation;

    private static Dictionary<string, string?> Champs(
        string? conduite, string? travail, string? distinction, string? decision, string? appreciationGenerale, string? motifEcart,
        decimal? noteConduite, string? motifConduite) =>
        new()
        {
            ["Conduite"] = conduite,
            ["Travail"] = travail,
            ["Distinction"] = distinction,
            ["Decision"] = decision,
            ["AppreciationGenerale"] = appreciationGenerale,
            ["MotifEcart"] = motifEcart,
            ["NoteConduite"] = noteConduite?.ToString(CultureInfo.InvariantCulture),
            ["MotifConduite"] = motifConduite,
        };

    /// <summary>Les seuls champs qui changent, avant et après (un champ vidé apparaît avec la valeur null).</summary>
    private static (Dictionary<string, object?> Anciennes, Dictionary<string, object?> Nouvelles) Differences(
        Dictionary<string, string?> avant, Dictionary<string, string?> apres)
    {
        var anciennes = new Dictionary<string, object?>();
        var nouvelles = new Dictionary<string, object?>();
        foreach (var (champ, valeur) in apres)
        {
            if (string.Equals(avant[champ], valeur, StringComparison.Ordinal))
                continue;

            anciennes[champ] = avant[champ];
            nouvelles[champ] = valeur;
        }

        return (anciennes, nouvelles);
    }
}
