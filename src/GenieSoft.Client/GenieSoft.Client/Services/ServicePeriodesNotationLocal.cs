using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IPeriodeNotationRepository.</summary>
public sealed class ServicePeriodesNotationLocal : IPeriodeNotationRepository
{
    public async Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPeriodeNotationRepository(contexte);
        var periodes = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return periodes.Select(p => new PeriodeNotationApiDto(p.Id, p.AnneeScolaireId, p.Nom, p.DateDebut, p.DateFin, p.Cloturee, p.EstEnCoursLe(DateTime.Today))).ToList();
    }

    private static Dictionary<string, object?> Valeurs(string nom, DateTime debut, DateTime fin) =>
        new()
        {
            ["Nom"] = nom,
            ["DateDebut"] = ReglesAnneeScolaire.Formater(debut),
            ["DateFin"] = ReglesAnneeScolaire.Formater(fin),
        };

    private static List<PeriodeExistante> Existantes(IEnumerable<PeriodeNotation> periodes, Guid anneeId) =>
        periodes.Where(p => p.AnneeScolaireId == anneeId).Select(p => new PeriodeExistante(p.Id, p.Nom, p.DateDebut, p.DateFin)).ToList();

    /// <summary>Crée une période (trimestre, semestre…) : droit <c>periode_notation.creer</c>, règles du Domaine (dans les dates de
    /// l'année, aucun chevauchement, nom unique dans l'année — RAPPORT.md §96), audit dans la même sauvegarde.</summary>
    public async Task<Guid> CreerPeriodeNotationAsync(CreerPeriodeNotationApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.PeriodeNotationCreer, GardeDroits.MessageRefus("créer une période de notation"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPeriodeNotationRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var annee = await new LocalAnneeScolaireRepository(contexte).ObtenirParIdAsync(requete.AnneeScolaireId, etablissementId, ct)
            ?? throw new DomainException("Année scolaire introuvable.");
        ReglesPeriodeNotation.Valider(requete.Nom, requete.DateDebut, requete.DateFin,
            new BornesAnnee(annee.Libelle, annee.DateDebut, annee.DateFin),
            Existantes(await repository.ObtenirToutesAsync(etablissementId, ct), annee.Id)).LeverSiInvalide();

        var nom = TexteNormalise.Nettoyer(requete.Nom);
        var debut = DatesCalendaires.Enregistrable(requete.DateDebut);
        var fin = DatesCalendaires.Enregistrable(requete.DateFin);
        var periode = new PeriodeNotation(etablissementId, requete.AnneeScolaireId, nom, debut, fin);

        repository.Ajouter(periode);
        var valeursCreation = Valeurs(nom, debut, fin);
        valeursCreation["Annee"] = annee.Libelle;
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(PeriodeNotation), periode.Id,
            valeursCreation, module: ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);

        return periode.Id;
    }

    public async Task ModifierPeriodeNotationAsync(Guid periodeNotationId, ModifierPeriodeNotationApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.PeriodeNotationModifier, GardeDroits.MessageRefus("modifier une période de notation"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPeriodeNotationRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var periode = await repository.ObtenirParIdAsync(periodeNotationId, etablissementId, ct)
            ?? throw new DomainException("Période de notation introuvable.");

        var annee = await new LocalAnneeScolaireRepository(contexte).ObtenirParIdAsync(periode.AnneeScolaireId, etablissementId, ct);
        ReglesPeriodeNotation.Valider(requete.Nom, requete.DateDebut, requete.DateFin,
            annee is null ? null : new BornesAnnee(annee.Libelle, annee.DateDebut, annee.DateFin),
            Existantes(await repository.ObtenirToutesAsync(etablissementId, ct), periode.AnneeScolaireId), ignorerId: periodeNotationId)
            .LeverSiInvalide();

        var anciennes = Valeurs(periode.Nom, periode.DateDebut, periode.DateFin);
        var nom = TexteNormalise.Nettoyer(requete.Nom);
        var debut = DatesCalendaires.Enregistrable(requete.DateDebut);
        var fin = DatesCalendaires.Enregistrable(requete.DateFin);

        periode.Modifier(nom, debut, fin, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(PeriodeNotation), periode.Id, Valeurs(nom, debut, fin),
            anciennes, ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ArchiverPeriodeNotationAsync(Guid periodeNotationId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.PeriodeNotationArchiver, GardeDroits.MessageRefus("archiver une période de notation"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPeriodeNotationRepository(contexte);
        var periode = await repository.ObtenirParIdAsync(periodeNotationId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Période de notation introuvable.");

        var dependants = await ServiceDependantsLocal.PeriodeAsync(contexte, periodeNotationId, ct);
        if (dependants.EstBloquant)
            throw new DomainException(dependants.MessagePeriode(periode.Nom));

        periode.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Archivage, nameof(PeriodeNotation), periode.Id, null,
            Valeurs(periode.Nom, periode.DateDebut, periode.DateFin), ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);
    }
}
