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
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IAnneeScolaireRepository, en remplacement de ServiceAnneesScolaires (HTTP).</summary>
public sealed class ServiceAnneesScolairesLocal : IAnneeScolaireRepository
{
    public async Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalAnneeScolaireRepository(contexte);
        var annees = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        // RAPPORT §218 : statut calculé à partir des dates (jour UTC, le même que le serveur), jamais l'ancien statut enregistré.
        var datees = ReglesStatutAnnee.Datees(annees);
        var aujourdHui = DateTime.UtcNow;
        return annees.Select(a => new AnneeScolaireApiDto(a.Id, a.Libelle, a.DateDebut, a.DateFin,
            ReglesStatutAnnee.Calculer(a.Id, datees, aujourdHui).ToString(), a.RouverteLe is not null)).ToList();
    }

    private static IReadOnlyDictionary<string, object?> Valeurs(string libelle, DateTime debut, DateTime fin) =>
        new Dictionary<string, object?>
        {
            ["Libelle"] = libelle,
            ["DateDebut"] = ReglesAnneeScolaire.Formater(debut),
            ["DateFin"] = ReglesAnneeScolaire.Formater(fin),
        };

    /// <summary>Crée une année : droit <c>annee_scolaire.creer</c>, règles du Domaine (libellé unique, dates cohérentes, aucun
    /// chevauchement — RAPPORT.md §96), trace d'audit dans la même sauvegarde.</summary>
    public async Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.AnneeScolaireCreer, GardeDroits.MessageRefus("créer une année scolaire"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalAnneeScolaireRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        ReglesAnneeScolaire.Valider(requete.Libelle, requete.DateDebut, requete.DateFin,
            ReglesAnneeScolaire.Existantes(await repository.ObtenirToutesAsync(etablissementId, ct)), aujourdHui: DateTime.UtcNow).LeverSiInvalide();

        var libelle = TexteNormalise.Nettoyer(requete.Libelle);
        var debut = DatesCalendaires.Enregistrable(requete.DateDebut);
        var fin = DatesCalendaires.Enregistrable(requete.DateFin);
        var idsPris = await contexte.AnneesScolaires.Where(a => a.EtablissementId == etablissementId).Select(a => a.Id).ToListAsync(ct);
        var annee = new AnneeScolaire(etablissementId, libelle, debut, fin, AnneeScolaire.IdentifiantLibre(etablissementId, debut, fin, idsPris.Contains));

        repository.Ajouter(annee);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(AnneeScolaire), annee.Id, Valeurs(libelle, debut, fin),
            module: ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);

        return annee.Id;
    }

    public async Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.AnneeScolaireModifier, GardeDroits.MessageRefus("modifier une année scolaire"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalAnneeScolaireRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var annee = await repository.ObtenirParIdAsync(anneeScolaireId, etablissementId, ct)
            ?? throw new DomainException("Année scolaire introuvable.");

        var periodes = await new LocalPeriodeNotationRepository(contexte).ObtenirToutesAsync(etablissementId, ct);
        var toutes = await repository.ObtenirToutesAsync(etablissementId, ct);
        ReglesAnneeScolaire.Valider(requete.Libelle, requete.DateDebut, requete.DateFin,
            ReglesAnneeScolaire.Existantes(toutes), ignorerId: anneeScolaireId,
            periodesDeLAnnee: periodes.Where(p => p.AnneeScolaireId == anneeScolaireId).Select(p => new PeriodeExistante(p.Id, p.Nom, p.DateDebut, p.DateFin)))
            .LeverSiInvalide();

        var anciennes = Valeurs(annee.Libelle, annee.DateDebut, annee.DateFin);
        var libelle = TexteNormalise.Nettoyer(requete.Libelle);
        var debut = DatesCalendaires.Enregistrable(requete.DateDebut);
        var fin = DatesCalendaires.Enregistrable(requete.DateFin);

        annee.Modifier(libelle, debut, fin, DateTime.UtcNow, ReglesStatutAnnee.Calculer(annee, toutes, DateTime.UtcNow));
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(AnneeScolaire), annee.Id, Valeurs(libelle, debut, fin),
            anciennes, ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.AnneeScolaireArchiver, GardeDroits.MessageRefus("archiver une année scolaire"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalAnneeScolaireRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var annee = await repository.ObtenirParIdAsync(anneeScolaireId, etablissementId, ct)
            ?? throw new DomainException("Année scolaire introuvable.");

        var dependants = await ServiceDependantsLocal.AnneeAsync(contexte, anneeScolaireId, ct);
        if (dependants.EstBloquant)
            throw new DomainException(dependants.MessageAnnee(annee.Libelle));

        // Une année vide s'archive avec ses périodes : sinon elles resteraient orphelines dans les listes.
        var maintenant = DateTime.UtcNow;
        foreach (var periode in await new LocalPeriodeNotationRepository(contexte).ObtenirToutesAsync(etablissementId, ct))
        {
            if (periode.AnneeScolaireId == anneeScolaireId)
                periode.MarquerSupprime(SessionUtilisateur.UtilisateurId, maintenant);
        }

        annee.MarquerSupprime(SessionUtilisateur.UtilisateurId, maintenant);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Archivage, nameof(AnneeScolaire), annee.Id, null,
            Valeurs(annee.Libelle, annee.DateDebut, annee.DateFin), ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);
    }
}
