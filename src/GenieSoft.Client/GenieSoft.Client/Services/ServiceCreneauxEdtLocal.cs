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

        return filtres.Select(c => new CreneauEdtApiDto(c.Id, c.ClasseId, c.MatiereId, c.EnseignantId, c.AnneeScolaireId, c.JourSemaine, c.HeureDebut, c.HeureFin, c.Salle)).ToList();
    }

    public async Task<Guid> CreerCreneauAsync(CreerCreneauApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CreneauEdtCreer, GardeDroits.MessageRefus("créer un créneau"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalCreneauEdtRepository(contexte);
        var creneau = new CreneauEdt(
            ConfigurationClient.Actuelle.EtablissementId, requete.ClasseId, requete.MatiereId, requete.EnseignantId,
            requete.AnneeScolaireId, requete.JourSemaine, requete.HeureDebut, requete.HeureFin, requete.Salle);

        await VerifierDisponibiliteAsync(repository, creneau.ClasseId, creneau.EnseignantId, creneau.Salle,
            creneau.AnneeScolaireId, creneau.JourSemaine, creneau.HeureDebut, creneau.HeureFin, creneauAExclure: null, ct);

        repository.Ajouter(creneau);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(CreneauEdt), creneau.Id,
            Valeurs(creneau), module: ModulesAudit.EmploiDuTemps);
        await contexte.SaveChangesAsync(ct);
        return creneau.Id;
    }

    public async Task ModifierCreneauAsync(Guid creneauId, ModifierCreneauApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CreneauEdtModifier, GardeDroits.MessageRefus("modifier un créneau"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalCreneauEdtRepository(contexte);
        var creneau = await repository.ObtenirParIdAsync(creneauId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Créneau introuvable.");

        await VerifierDisponibiliteAsync(repository, creneau.ClasseId, requete.EnseignantId, requete.Salle,
            creneau.AnneeScolaireId, requete.JourSemaine, requete.HeureDebut, requete.HeureFin, creneau.Id, ct);

        var anciennes = Valeurs(creneau);
        creneau.Modifier(requete.MatiereId, requete.EnseignantId, requete.JourSemaine, requete.HeureDebut, requete.HeureFin, requete.Salle, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(CreneauEdt), creneau.Id,
            Valeurs(creneau), anciennes, ModulesAudit.EmploiDuTemps);
        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Refuse le créneau si la classe, l'enseignant ou la salle sont déjà pris au même moment
    /// (Point 8.1 de l'audit) : le message nomme la ressource, le jour et la plage.</summary>
    private static async Task VerifierDisponibiliteAsync(
        LocalCreneauEdtRepository repository, Guid classeId, Guid enseignantId, string? salle, Guid anneeScolaireId,
        int jourSemaine, TimeSpan heureDebut, TimeSpan heureFin, Guid? creneauAExclure, CancellationToken ct)
    {
        var existants = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);
        var conflits = DisponibiliteCreneaux.Rechercher(
            existants.Select(c => new CreneauEdtApiDto(c.Id, c.ClasseId, c.MatiereId, c.EnseignantId, c.AnneeScolaireId, c.JourSemaine, c.HeureDebut, c.HeureFin, c.Salle)),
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
