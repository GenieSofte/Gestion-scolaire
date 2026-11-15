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

public sealed record PeriodeEdtApiDto(Guid Id, Guid ClasseId, Guid AnneeScolaireId, DateTime DateDebut, DateTime DateFin, string? Libelle);

/// <summary>Périodes de validité de l'emploi du temps d'une classe (une année entière, ou une semaine).</summary>
public interface IServicePeriodesEdt
{
    /// <summary>Périodes non archivées de la classe, par date de début.</summary>
    Task<IReadOnlyList<PeriodeEdtApiDto>> ObtenirPeriodesAsync(Guid classeId, CancellationToken ct);

    /// <summary>Période de la classe qui contient <paramref name="jour"/>, ou null.</summary>
    Task<PeriodeEdtApiDto?> TrouverPeriodeAsync(Guid classeId, DateTime jour, CancellationToken ct);

    Task<Guid> CreerPeriodeAsync(Guid classeId, Guid anneeScolaireId, DateTime dateDebut, DateTime dateFin, string? libelle, CancellationToken ct);

    Task ModifierPeriodeAsync(Guid periodeId, DateTime dateDebut, DateTime dateFin, string? libelle, CancellationToken ct);

    /// <summary>Archive la période et ses créneaux (jamais de suppression).</summary>
    Task ArchiverPeriodeAsync(Guid periodeId, CancellationToken ct);

    /// <summary>Copie la période décalée de sa durée arrondie à la semaine (semaine → semaine suivante) avec ses créneaux.
    /// Refus clair si la nouvelle période chevauche une autre période de la classe ou sort de l'année. Renvoie l'Id de la copie.</summary>
    Task<Guid> DupliquerVersPeriodeSuivanteAsync(Guid periodeId, CancellationToken ct);
}

/// <summary>Implémentation locale (SQLite) d'<see cref="IServicePeriodesEdt"/>. Mêmes droits que les créneaux (creneau_edt.*).</summary>
public sealed class ServicePeriodesEdtLocal : IServicePeriodesEdt
{
    private static PeriodeEdtApiDto VersDto(PeriodeEdt p) => new(p.Id, p.ClasseId, p.AnneeScolaireId, p.DateDebut, p.DateFin, p.Libelle);

    private static IReadOnlyDictionary<string, object?> Valeurs(PeriodeEdt p) => new Dictionary<string, object?>
    {
        ["ClasseId"] = p.ClasseId,
        ["DateDebut"] = p.DateDebut.ToString("yyyy-MM-dd"),
        ["DateFin"] = p.DateFin.ToString("yyyy-MM-dd"),
        ["Libelle"] = p.Libelle,
    };

    public async Task<IReadOnlyList<PeriodeEdtApiDto>> ObtenirPeriodesAsync(Guid classeId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return (await new LocalPeriodeEdtRepository(contexte).ObtenirParClasseAsync(classeId, ConfigurationClient.Actuelle.EtablissementId, ct))
            .Select(VersDto).ToList();
    }

    public async Task<PeriodeEdtApiDto?> TrouverPeriodeAsync(Guid classeId, DateTime jour, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var periodes = await new LocalPeriodeEdtRepository(contexte).ObtenirParClasseAsync(classeId, ConfigurationClient.Actuelle.EtablissementId, ct);
        return periodes.FirstOrDefault(p => p.Contient(jour)) is { } trouvee ? VersDto(trouvee) : null;
    }

    public async Task<Guid> CreerPeriodeAsync(Guid classeId, Guid anneeScolaireId, DateTime dateDebut, DateTime dateFin, string? libelle, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CreneauEdtCreer, GardeDroits.MessageRefus("créer une période d'emploi du temps"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var periode = new PeriodeEdt(ConfigurationClient.Actuelle.EtablissementId, classeId, anneeScolaireId, dateDebut, dateFin, libelle);
        await VerifierAsync(contexte, periode, ct);

        new LocalPeriodeEdtRepository(contexte).Ajouter(periode);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(PeriodeEdt), periode.Id, Valeurs(periode), module: ModulesAudit.EmploiDuTemps);
        await contexte.SaveChangesAsync(ct);
        return periode.Id;
    }

    public async Task ModifierPeriodeAsync(Guid periodeId, DateTime dateDebut, DateTime dateFin, string? libelle, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CreneauEdtModifier, GardeDroits.MessageRefus("modifier une période d'emploi du temps"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var periode = await ObtenirAsync(contexte, periodeId, ct);
        var anciennes = Valeurs(periode);
        periode.Modifier(dateDebut, dateFin, libelle, DateTime.UtcNow);
        await VerifierAsync(contexte, periode, ct);

        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(PeriodeEdt), periode.Id, Valeurs(periode), anciennes, ModulesAudit.EmploiDuTemps);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ArchiverPeriodeAsync(Guid periodeId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CreneauEdtArchiver, GardeDroits.MessageRefus("archiver une période d'emploi du temps"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var periode = await ObtenirAsync(contexte, periodeId, ct);
        var maintenant = DateTime.UtcNow;
        periode.MarquerSupprime(SessionUtilisateur.UtilisateurId, maintenant);
        foreach (var creneau in (await new LocalCreneauEdtRepository(contexte).ObtenirTousAsync(periode.EtablissementId, ct)).Where(c => c.PeriodeEdtId == periode.Id))
            creneau.MarquerSupprime(SessionUtilisateur.UtilisateurId, maintenant);

        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Archivage, nameof(PeriodeEdt), periode.Id, null, Valeurs(periode), ModulesAudit.EmploiDuTemps);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task<Guid> DupliquerVersPeriodeSuivanteAsync(Guid periodeId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CreneauEdtCreer, GardeDroits.MessageRefus("dupliquer une période d'emploi du temps"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var source = await ObtenirAsync(contexte, periodeId, ct);
        var decalage = source.DecalageVersSuivante();
        var copie = new PeriodeEdt(source.EtablissementId, source.ClasseId, source.AnneeScolaireId,
            source.DateDebut + decalage, source.DateFin + decalage, source.Libelle);
        await VerifierAsync(contexte, copie, ct);
        new LocalPeriodeEdtRepository(contexte).Ajouter(copie);

        var creneaux = new LocalCreneauEdtRepository(contexte);
        foreach (var c in (await creneaux.ObtenirTousAsync(source.EtablissementId, ct)).Where(c => c.PeriodeEdtId == source.Id).ToList())
        {
            var nouveau = new CreneauEdt(c.EtablissementId, c.ClasseId, c.MatiereId, c.EnseignantId, c.AnneeScolaireId,
                c.JourSemaine, c.HeureDebut, c.HeureFin, c.Salle, copie.Id);
            // Enseignant ou salle pris par une autre classe pendant la nouvelle période : refus, rien n'est enregistré.
            await ServiceCreneauxEdtLocal.VerifierDisponibiliteAsync(contexte, creneaux, nouveau.ClasseId, nouveau.EnseignantId, nouveau.Salle,
                nouveau.AnneeScolaireId, nouveau.JourSemaine, nouveau.HeureDebut, nouveau.HeureFin, creneauAExclure: null, copie.Id, ct);
            creneaux.Ajouter(nouveau);
        }

        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(PeriodeEdt), copie.Id, Valeurs(copie), module: ModulesAudit.EmploiDuTemps);
        await contexte.SaveChangesAsync(ct);
        return copie.Id;
    }

    private static async Task<PeriodeEdt> ObtenirAsync(GenieSoftLocalDbContext contexte, Guid periodeId, CancellationToken ct) =>
        await new LocalPeriodeEdtRepository(contexte).ObtenirParIdAsync(periodeId, ConfigurationClient.Actuelle.EtablissementId, ct)
        ?? throw new DomainException("Période d'emploi du temps introuvable.");

    private static async Task VerifierAsync(GenieSoftLocalDbContext contexte, PeriodeEdt periode, CancellationToken ct)
    {
        var annee = await new LocalAnneeScolaireRepository(contexte).ObtenirParIdAsync(periode.AnneeScolaireId, periode.EtablissementId, ct)
            ?? throw new DomainException("Année scolaire introuvable.");
        PeriodeEdt.VerifierDansAnnee(periode.DateDebut, periode.DateFin, annee);
        PeriodeEdt.VerifierSansChevauchement(periode,
            await new LocalPeriodeEdtRepository(contexte).ObtenirParClasseAsync(periode.ClasseId, periode.EtablissementId, ct));
    }
}
