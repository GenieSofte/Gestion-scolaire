using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'ICreneauEdtRepository (Client.Services).</summary>
public sealed class ServiceCreneauxEdtLocal : ICreneauEdtRepository
{
    private static IReadOnlyDictionary<string, object?> Valeurs(CreneauEdt creneau) => new Dictionary<string, object?>
    {
        ["ClasseId"] = creneau.ClasseId,
        ["MatiereId"] = creneau.MatiereId,
        ["EnseignantId"] = creneau.EnseignantId,
        ["JourSemaine"] = creneau.JourSemaine,
        ["HeureDebut"] = creneau.HeureDebut.ToString(),
        ["HeureFin"] = creneau.HeureFin.ToString(),
        ["Salle"] = creneau.Salle,
        ["PeriodeEdtId"] = creneau.PeriodeEdtId,
    };

    public async Task<IReadOnlyList<CreneauEdtApiDto>> ObtenirCreneauxAsync(Guid? classeId, Guid? enseignantId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalCreneauEdtRepository(contexte);
        var creneaux = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        var filtres = creneaux.AsEnumerable();
        if (classeId.HasValue) filtres = filtres.Where(c => c.ClasseId == classeId.Value);
        if (enseignantId.HasValue) filtres = filtres.Where(c => c.EnseignantId == enseignantId.Value);
        // Un enseignant ne voit que ses propres créneaux (RAPPORT.md §146).
        if (await PerimetreSession.ObtenirAsync(contexte, ct) is { } perimetre) filtres = filtres.Where(c => c.EnseignantId == perimetre.EnseignantId);

        return filtres.Select(c => new CreneauEdtApiDto(c.Id, c.ClasseId, c.MatiereId, c.EnseignantId, c.AnneeScolaireId, c.JourSemaine, c.HeureDebut, c.HeureFin, c.Salle, c.PeriodeEdtId)).ToList();
    }

    public async Task<Guid> CreerCreneauAsync(CreerCreneauApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CreneauEdtCreer, GardeDroits.MessageRefus("créer un créneau"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        await CoherenceLocale.VerifierCreneauAsync(contexte, requete.ClasseId, requete.MatiereId, requete.EnseignantId, requete.AnneeScolaireId, ct);
        var repository = new LocalCreneauEdtRepository(contexte);
        var periodeEdtId = requete.PeriodeEdtId ?? await PeriodeAnneeEntiereSiAucuneAsync(contexte, requete.ClasseId, requete.AnneeScolaireId, ct);
        var creneau = new CreneauEdt(
            ConfigurationClient.Actuelle.EtablissementId, requete.ClasseId, requete.MatiereId, requete.EnseignantId,
            requete.AnneeScolaireId, requete.JourSemaine, requete.HeureDebut, requete.HeureFin, requete.Salle, periodeEdtId);
        if (creneau.PeriodeEdtId is { } periodeId)
            CreneauEdt.VerifierPeriode(creneau, contexte.PeriodesEdt.Local.FirstOrDefault(p => p.Id == periodeId) // créée juste au-dessus
                ?? await new LocalPeriodeEdtRepository(contexte).ObtenirParIdAsync(periodeId, creneau.EtablissementId, ct));

        await VerifierDisponibiliteAsync(contexte, repository, creneau.ClasseId, creneau.EnseignantId, creneau.Salle,
            creneau.AnneeScolaireId, creneau.JourSemaine, creneau.HeureDebut, creneau.HeureFin, creneauAExclure: null, creneau.PeriodeEdtId, ct);

        repository.Ajouter(creneau);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(CreneauEdt), creneau.Id,
            Valeurs(creneau), module: ModulesAudit.EmploiDuTemps);
        await contexte.SaveChangesAsync(ct);
        return creneau.Id;
    }

    /// <summary>Créneau sans période dans une classe qui n'en a aucune : rattaché à la période « Année entière » (Id déterministe,
    /// la même que le serveur), créée au besoin. Une classe qui a déjà des périodes garde le créneau sans période (valable partout).</summary>
    private static async Task<Guid?> PeriodeAnneeEntiereSiAucuneAsync(GenieSoftLocalDbContext contexte, Guid classeId, Guid anneeScolaireId, CancellationToken ct)
    {
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var periodes = new LocalPeriodeEdtRepository(contexte);
        var id = PeriodeEdt.IdAnneeEntiere(classeId, anneeScolaireId);
        var existantes = await periodes.ObtenirParClasseAsync(classeId, etablissementId, ct);
        if (existantes.Any(p => p.Id == id)) return id;
        if (existantes.Count > 0) return null;
        var annee = await new LocalAnneeScolaireRepository(contexte).ObtenirParIdAsync(anneeScolaireId, etablissementId, ct);
        if (annee is null) return null; // année inconnue du poste : le créneau reste valable toute l'année sans période
        periodes.Ajouter(new PeriodeEdt(etablissementId, classeId, anneeScolaireId, annee.DateDebut, annee.DateFin, PeriodeEdt.LibelleAnneeEntiere, id));
        return id;
    }

    public async Task ModifierCreneauAsync(Guid creneauId, ModifierCreneauApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CreneauEdtModifier, GardeDroits.MessageRefus("modifier un créneau"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalCreneauEdtRepository(contexte);
        var creneau = await repository.ObtenirParIdAsync(creneauId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Créneau introuvable.");

        // Travail 23 : seul un changement de matière ou d'enseignant est contrôlé ; un créneau ancien garde ses valeurs.
        if (requete.MatiereId != creneau.MatiereId || requete.EnseignantId != creneau.EnseignantId)
            await CoherenceLocale.VerifierCreneauAsync(contexte, creneau.ClasseId, requete.MatiereId, requete.EnseignantId, creneau.AnneeScolaireId, ct);

        await VerifierDisponibiliteAsync(contexte, repository, creneau.ClasseId, requete.EnseignantId, requete.Salle,
            creneau.AnneeScolaireId, requete.JourSemaine, requete.HeureDebut, requete.HeureFin, creneau.Id, creneau.PeriodeEdtId, ct);

        var anciennes = Valeurs(creneau);
        creneau.Modifier(requete.MatiereId, requete.EnseignantId, requete.JourSemaine, requete.HeureDebut, requete.HeureFin, requete.Salle, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(CreneauEdt), creneau.Id,
            Valeurs(creneau), anciennes, ModulesAudit.EmploiDuTemps);
        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Refuse le créneau si la classe, l'enseignant ou la salle sont déjà pris au même moment
    /// (Point 8.1 de l'audit) : le message nomme la ressource, le jour et la plage. Seuls comptent les créneaux dont la période recoupe
    /// celle du créneau (une semaine ne gêne pas la suivante) ; un créneau sans période recoupe tout.</summary>
    /// <summary>Deux cours peuvent-ils se tenir le même jour ? Leurs périodes doivent se recouper ; et un cours de période longue (ou sans
    /// période) n'a pas lieu pendant une semaine personnalisée de SA classe, qui le remplace (RAPPORT.md §163). Même règle que l'écran.</summary>
    public static bool ActifsEnMemeTemps(IReadOnlyDictionary<Guid, PeriodeEdt> periodes, Guid? periodeA, Guid classeA, Guid? periodeB, Guid classeB)
    {
        (DateTime Debut, DateTime Fin, bool Courte) Plage(Guid? id) =>
            id is { } x && periodes.TryGetValue(x, out var p) && !p.EstSupprime
                ? (p.DateDebut.Date, p.DateFin.Date, PeriodeEdt.EstCourte(p.DateDebut, p.DateFin))
                : (DateTime.MinValue, DateTime.MaxValue, false);
        var a = Plage(periodeA);
        var b = Plage(periodeB);
        if (!(a.Debut <= b.Fin && b.Debut <= a.Fin)) return false;
        if (a.Courte == b.Courte) return true;

        // L'un est une semaine personnalisée, l'autre un cours de l'année : ce dernier est remplacé si sa classe a une semaine
        // personnalisée qui couvre ces jours-là.
        var (semaine, classeAnnuelle) = a.Courte ? (a, classeB) : (b, classeA);
        return !periodes.Values.Any(p => !p.EstSupprime && p.ClasseId == classeAnnuelle && PeriodeEdt.EstCourte(p.DateDebut, p.DateFin)
                                         && p.DateDebut.Date <= semaine.Debut && semaine.Fin <= p.DateFin.Date);
    }

    internal static async Task VerifierDisponibiliteAsync(
        GenieSoftLocalDbContext contexte, LocalCreneauEdtRepository repository, Guid classeId, Guid enseignantId, string? salle, Guid anneeScolaireId,
        int jourSemaine, TimeSpan heureDebut, TimeSpan heureFin, Guid? creneauAExclure, Guid? periodeEdtId, CancellationToken ct)
    {
        var existants = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);
        var periodes = await contexte.PeriodesEdt.AsNoTracking().ToDictionaryAsync(p => p.Id, ct);
        foreach (var ajoutee in contexte.PeriodesEdt.Local) periodes[ajoutee.Id] = ajoutee; // période pas encore enregistrée (duplication)
        var conflits = DisponibiliteCreneaux.Rechercher(
            existants.Where(c => ActifsEnMemeTemps(periodes, periodeEdtId, classeId, c.PeriodeEdtId, c.ClasseId)).Select(c => new CreneauEdtApiDto(c.Id, c.ClasseId, c.MatiereId, c.EnseignantId, c.AnneeScolaireId, c.JourSemaine, c.HeureDebut, c.HeureFin, c.Salle, c.PeriodeEdtId)),
            classeId, enseignantId, salle, anneeScolaireId, jourSemaine, heureDebut, heureFin, creneauAExclure);

        if (conflits.Count > 0)
        {
            throw new DomainException(string.Join(" ", conflits.Select(c => c.Message)));
        }
    }

    public async Task ArchiverCreneauAsync(Guid creneauId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CreneauEdtArchiver, GardeDroits.MessageRefus("archiver un créneau"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalCreneauEdtRepository(contexte);
        var creneau = await repository.ObtenirParIdAsync(creneauId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Créneau introuvable.");

        var anciennes = Valeurs(creneau);
        creneau.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Archivage, nameof(CreneauEdt), creneau.Id, null,
            anciennes, ModulesAudit.EmploiDuTemps);
        await contexte.SaveChangesAsync(ct);
    }
}
