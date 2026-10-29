using System;
using System.Collections.Generic;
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

/// <summary>Implémentation locale (SQLite) d'IPresenceRepository, en remplacement de ServicePresences (HTTP).</summary>
public sealed class ServicePresencesLocal : IPresenceRepository
{
    public async Task<IReadOnlyList<PresenceApiDto>> ObtenirPresencesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPresenceRepository(contexte);
        var presences = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);
        if (await PerimetreSession.ObtenirAsync(contexte, ct) is { } perimetre)
            presences = presences.Where(p => perimetre.PeutVoirClasse(p.ClasseId)).ToList();

        return presences.Select(p => new PresenceApiDto(
            p.Id, p.EleveId, p.ClasseId, p.Date, (StatutPresenceApi)p.Statut, p.MotifAbsenceId,
            p.JustificationStatut is null ? null : (StatutJustificationApi)p.JustificationStatut, p.EnregistrePar, p.MatiereId)).ToList();
    }

    public async Task<Guid> CreerPresenceAsync(CreerPresenceApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.PresenceCreer, GardeDroits.MessageRefus("faire l'appel"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        await PerimetreSession.ExigerClasseAsync(contexte, requete.ClasseId, ct);
        var repository = new LocalPresenceRepository(contexte);
        var presence = new Presence(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.EleveId, requete.ClasseId, requete.Date, (StatutPresence)requete.Statut, requete.MotifAbsenceId,
            justificationStatut: null, SessionUtilisateur.UtilisateurId, requete.MatiereId);

        repository.Ajouter(presence);

        var historique = new LocalHistoriquePresenceRepository(contexte);
        historique.Ajouter(new HistoriquePresence(
            ConfigurationClient.Actuelle.EtablissementId, presence.Id, TypeActionHistoriquePresence.Creation,
            ancienStatut: null, (StatutPresence)requete.Statut, ancienMotifAbsenceId: null, requete.MotifAbsenceId,
            ancienneJustification: null, nouvelleJustification: null, SessionUtilisateur.UtilisateurId, DateTime.UtcNow));

        await contexte.SaveChangesAsync(ct);

        return presence.Id;
    }

    public async Task JustifierAsync(Guid id, JustifierPresenceApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.PresenceJustifier, GardeDroits.MessageRefus("justifier une absence"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPresenceRepository(contexte);
        var presence = await repository.ObtenirParIdAsync(id, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Présence introuvable.");

        var ancienneJustification = presence.JustificationStatut;
        var maintenant = DateTime.UtcNow;

        // Délai de justification (RAPPORT.md §138) : au-delà, refusé, sauf pour la direction, et alors noté au journal d'audit.
        // Contrôlé sur le poste : le serveur ne revérifie pas les présences poussées (aucune ne l'était déjà).
        if ((StatutJustification)requete.NouveauStatut == StatutJustification.Justifiee)
        {
            var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
            var delai = await contexte.Etablissements.AsNoTracking()
                .Where(e => e.Id == etablissementId).Select(e => (int?)e.DelaiJustificationAbsenceJours).FirstOrDefaultAsync(ct) ?? 5;
            if (ReglesJustificationAbsence.EstHorsDelai(presence.Date, delai, DateTime.Today))
            {
                if (!GardeDroits.Autorise(CodesPermission.PresenceJustifierHorsDelai))
                    throw new DomainException(ReglesJustificationAbsence.MessageHorsDelai(presence.Date, delai));

                var eleve = await contexte.Eleves.AsNoTracking().FirstOrDefaultAsync(e => e.Id == presence.EleveId, ct);
                JournalAuditDecisions.Ajouter(contexte, ActionsAudit.JustificationHorsDelai, nameof(Presence), presence.Id,
                    new Dictionary<string, object?>
                    {
                        ["Eleve"] = eleve is null ? null : $"{eleve.Prenom} {eleve.Nom}",
                        ["DateAbsence"] = presence.Date.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.GetCultureInfo("fr-FR")),
                        ["DelaiJours"] = delai,
                    },
                    module: ModulesAudit.Eleve);
            }
        }

        presence.Justifier((StatutJustification)requete.NouveauStatut, maintenant);

        var historique = new LocalHistoriquePresenceRepository(contexte);
        historique.Ajouter(new HistoriquePresence(
            ConfigurationClient.Actuelle.EtablissementId, presence.Id, TypeActionHistoriquePresence.Justification,
            ancienStatut: null, nouveauStatut: null, ancienMotifAbsenceId: null, nouveauMotifAbsenceId: null,
            ancienneJustification, (StatutJustification)requete.NouveauStatut, SessionUtilisateur.UtilisateurId, maintenant));

        await contexte.SaveChangesAsync(ct);
    }

    public async Task ModifierPresenceAsync(Guid id, ModifierPresenceApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.PresenceModifier, GardeDroits.MessageRefus("modifier une présence"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPresenceRepository(contexte);
        var presence = await repository.ObtenirParIdAsync(id, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Présence introuvable.");

        // Un enseignant corrige son appel jusqu'au soir même ; ensuite, c'est la vie scolaire (RAPPORT.md §146).
        if (await PerimetreSession.ObtenirAsync(contexte, ct) is { } perimetre)
        {
            if (!perimetre.PeutVoirClasse(presence.ClasseId)) throw new DomainException(PerimetreEnseignant.MessageHorsPerimetre);
            if (presence.Date.Date != DateTime.Today)
                throw new DomainException("L'appel d'un jour passé ne peut plus être corrigé par l'enseignant. Adressez-vous à la vie scolaire.");
        }

        var ancienStatut = presence.Statut;
        var ancienMotifAbsenceId = presence.MotifAbsenceId;
        var maintenant = DateTime.UtcNow;
        presence.Modifier((StatutPresence)requete.Statut, requete.MotifAbsenceId, maintenant);

        var historique = new LocalHistoriquePresenceRepository(contexte);
        historique.Ajouter(new HistoriquePresence(
            ConfigurationClient.Actuelle.EtablissementId, presence.Id, TypeActionHistoriquePresence.Modification,
            ancienStatut, (StatutPresence)requete.Statut, ancienMotifAbsenceId, requete.MotifAbsenceId,
            ancienneJustification: null, nouvelleJustification: null, SessionUtilisateur.UtilisateurId, maintenant));

        await contexte.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<HistoriquePresenceApiDto>> ObtenirHistoriqueAsync(Guid presenceId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalHistoriquePresenceRepository(contexte);
        var lignes = await repository.ObtenirParPresenceAsync(presenceId, ConfigurationClient.Actuelle.EtablissementId, ct);

        return lignes.Select(h => new HistoriquePresenceApiDto(
            h.Id, h.PresenceId, (TypeActionHistoriquePresenceApi)h.TypeAction,
            h.AncienStatut is null ? null : (StatutPresenceApi)h.AncienStatut, h.NouveauStatut is null ? null : (StatutPresenceApi)h.NouveauStatut,
            h.AncienMotifAbsenceId, h.NouveauMotifAbsenceId,
            h.AncienneJustification is null ? null : (StatutJustificationApi)h.AncienneJustification,
            h.NouvelleJustification is null ? null : (StatutJustificationApi)h.NouvelleJustification,
            h.ModifiePar, h.DateAction)).ToList();
    }
}
