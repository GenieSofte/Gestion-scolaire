using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Client.ViewModels.JournalAudit;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IJournalAuditRepository, en remplacement de ServiceJournalAudit (HTTP).
/// Reproduit exactement la résolution de nom d'ObtenirJournalAuditHandler (Application) : jointure
/// en mémoire sur les utilisateurs de l'établissement, "Utilisateur inconnu" si l'auteur n'est pas retrouvé.
///
/// RAPPORT.md §102, lot 1C : le journal n'est lisible que par qui détient <see cref="CodesPermission.JournalAuditConsulter"/> (le contrôleur serveur l'exige ; le service local
/// ne contrôlait rien, tout utilisateur connecté qui atteignait l'écran voyait qui avait fait quoi) ; la lecture est FILTRÉE ET PAGINÉE par la base (le journal grossit sans fin,
/// UC-016 interdit toute purge) ; les anciennes et nouvelles valeurs enregistrées sont enfin remontées.</summary>
public sealed class ServiceJournalAuditLocal : IJournalAuditRepository
{
    public const string MessageRefus = "Le journal d'audit est réservé aux administrateurs.";

    private const string AuteurInconnu = "Utilisateur inconnu";

    public async Task<IReadOnlyList<JournalAuditEntreeApiDto>> ObtenirJournalAuditAsync(CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.JournalAuditConsulter, MessageRefus);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var journalRepository = new LocalJournalAuditRepository(contexte);
        var utilisateurRepository = new LocalUtilisateurRepository(contexte);

        var entrees = await journalRepository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);
        var utilisateurs = await utilisateurRepository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);
        var nomsParId = utilisateurs.ToDictionary(u => u.Id, u => u.NomComplet);

        return entrees.Select(e => Projeter(e, nomsParId)).ToList();
    }

    public async Task<PageJournal> ObtenirPageAsync(FiltreJournal filtre, int page, int taillePage, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.JournalAuditConsulter, MessageRefus);

        taillePage = Math.Clamp(taillePage, 1, 200);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var utilisateurs = await new LocalUtilisateurRepository(contexte).ObtenirTousAsync(etablissementId, ct);
        var nomsParId = utilisateurs.ToDictionary(u => u.Id, u => u.NomComplet);

        var requete = contexte.JournauxAudit.AsNoTracking().Where(j => j.EtablissementId == etablissementId);

        if (filtre.UtilisateurId is { } auteur)
        {
            requete = requete.Where(j => j.UtilisateurId == auteur);
        }

        if (!string.IsNullOrEmpty(filtre.Module))
        {
            var module = filtre.Module;
            requete = requete.Where(j => j.Module == module);
        }

        if (!string.IsNullOrEmpty(filtre.Action))
        {
            var action = filtre.Action;
            requete = requete.Where(j => j.Action == action);
        }

        if (filtre.DebutUtc is { } debut)
        {
            requete = requete.Where(j => j.Horodatage >= debut);
        }

        if (filtre.FinUtc is { } fin)
        {
            requete = requete.Where(j => j.Horodatage < fin);
        }

        if (!string.IsNullOrWhiteSpace(filtre.Texte))
        {
            requete = AppliquerRecherche(requete, filtre.Texte, utilisateurs);
        }

        var total = await requete.CountAsync(ct);
        var totalPages = total == 0 ? 1 : (total + taillePage - 1) / taillePage;
        page = Math.Clamp(page, 1, totalPages);

        var ordonnee = filtre.TriParUtilisateur
            ? requete.OrderBy(j => contexte.Utilisateurs.Where(u => u.Id == j.UtilisateurId).Select(u => u.NomComplet).FirstOrDefault()).ThenByDescending(j => j.Horodatage)
            : filtre.PlusRecentDabord
                ? requete.OrderByDescending(j => j.Horodatage)
                : requete.OrderBy(j => j.Horodatage);

        // Le dernier critère de tri est l'identifiant : sans lui, deux entrées de même horodatage pourraient changer de place d'une page à l'autre.
        var lignes = await ordonnee.ThenBy(j => j.Id).Skip((page - 1) * taillePage).Take(taillePage).ToListAsync(ct);

        return new PageJournal(lignes.Select(e => Projeter(e, nomsParId)).ToList(), total, page, taillePage);
    }

    public async Task<OptionsFiltreJournal> ObtenirOptionsFiltreAsync(CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.JournalAuditConsulter, MessageRefus);

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var utilisateurs = await new LocalUtilisateurRepository(contexte).ObtenirTousAsync(etablissementId, ct);
        var nomsParId = utilisateurs.ToDictionary(u => u.Id, u => u.NomComplet);

        var journal = contexte.JournauxAudit.AsNoTracking().Where(j => j.EtablissementId == etablissementId);
        var auteurs = await journal.Select(j => j.UtilisateurId).Distinct().ToListAsync(ct);
        var modules = await journal.Where(j => j.Module != null).Select(j => j.Module!).Distinct().ToListAsync(ct);
        var actions = await journal.Select(j => j.Action).Distinct().ToListAsync(ct);

        return new OptionsFiltreJournal(
            auteurs.Select(id => new AuteurJournal(id, nomsParId.GetValueOrDefault(id, AuteurInconnu))).OrderBy(a => a.Nom, StringComparer.CurrentCultureIgnoreCase).ToList(),
            modules.OrderBy(m => m, StringComparer.Ordinal).ToList(),
            actions.OrderBy(a => a, StringComparer.Ordinal).ToList());
    }

    /// <summary>La recherche libre. Les libellés que l'utilisateur LIT (« mot de passe », « frais de scolarité ») ne sont pas ceux que la base STOCKE (« changement_mot_de_passe »,
    /// « frais ») : le terme est donc traduit en codes par <see cref="LibellesAudit"/> ; les noms d'auteurs se comparent sans casse ni accents ; les valeurs enregistrées
    /// (« Scolarité », « 6ème ») se cherchent telles quelles.</summary>
    private static IQueryable<JournalAudit> AppliquerRecherche(IQueryable<JournalAudit> requete, string texte, IReadOnlyList<Utilisateur> utilisateurs)
    {
        var terme = texte.Trim();
        var cleTerme = TexteNormalise.Cle(terme);
        var actions = LibellesAudit.ActionsCorrespondant(terme).ToList();
        var modules = LibellesAudit.ModulesCorrespondant(terme).ToList();
        var entites = LibellesAudit.EntitesCorrespondant(terme).ToList();
        var auteurs = cleTerme.Length == 0
            ? []
            : utilisateurs.Where(u => TexteNormalise.Cle(u.NomComplet).Contains(cleTerme, StringComparison.Ordinal)).Select(u => u.Id).ToList();

        // « % » et « _ » sont des jokers du LIKE : un terme qui les contient doit être cherché littéralement.
        var motif = MotifLike(terme);

        // Les gestionnaires du serveur enregistrent du JSON dont les accents sont ÉCHAPPÉS (« Réunion » est stocké « Réunion ») : le même terme est donc cherché
        // sous cette forme, sans quoi un mot que l'écran montre accentué ne serait pas retrouvé.
        var termeJson = JsonEncodedText.Encode(terme).ToString();
        var motifJson = termeJson == terme ? motif : MotifLike(termeJson);

        return requete.Where(j =>
            actions.Contains(j.Action)
            || (j.Module != null && modules.Contains(j.Module))
            || (j.TypeEntite != null && entites.Contains(j.TypeEntite))
            || auteurs.Contains(j.UtilisateurId)
            || (j.NouvellesValeurs != null && (EF.Functions.Like(j.NouvellesValeurs, motif, "\\") || EF.Functions.Like(j.NouvellesValeurs, motifJson, "\\")))
            || (j.AnciennesValeurs != null && (EF.Functions.Like(j.AnciennesValeurs, motif, "\\") || EF.Functions.Like(j.AnciennesValeurs, motifJson, "\\"))));
    }

    private static string MotifLike(string terme) => "%" + terme.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

    private static JournalAuditEntreeApiDto Projeter(JournalAudit e, IReadOnlyDictionary<Guid, string> nomsParId) =>
        new(e.Id, e.Horodatage, nomsParId.GetValueOrDefault(e.UtilisateurId, AuteurInconnu), e.Action, e.Module, e.TypeEntite,
            e.UtilisateurId, e.AnciennesValeurs, e.NouvellesValeurs);
}
