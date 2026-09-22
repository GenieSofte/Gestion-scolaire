using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IPresenceRepository, en remplacement de ServicePresences (HTTP).</summary>
public sealed class ServicePresencesLocal : IPresenceRepository
{
    public async Task<IReadOnlyList<PresenceApiDto>> ObtenirPresencesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPresenceRepository(contexte);
        var presences = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return presences.Select(p => new PresenceApiDto(
            p.Id, p.EleveId, p.ClasseId, p.Date, (StatutPresenceApi)p.Statut, p.MotifAbsenceId,
            p.JustificationStatut is null ? null : (StatutJustificationApi)p.JustificationStatut, p.EnregistrePar)).ToList();
    }

    public async Task<Guid> CreerPresenceAsync(CreerPresenceApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPresenceRepository(contexte);
        var presence = new Presence(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.EleveId, requete.ClasseId, requete.Date, (StatutPresence)requete.Statut, requete.MotifAbsenceId);

        repository.Ajouter(presence);
        await contexte.SaveChangesAsync(ct);

        return presence.Id;
    }

    public async Task JustifierAsync(Guid id, JustifierPresenceApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPresenceRepository(contexte);
        var presence = await repository.ObtenirParIdAsync(id, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Présence introuvable.");

        presence.Justifier((StatutJustification)requete.NouveauStatut, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ModifierPresenceAsync(Guid id, ModifierPresenceApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPresenceRepository(contexte);
        var presence = await repository.ObtenirParIdAsync(id, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Présence introuvable.");

        presence.Modifier((StatutPresence)requete.Statut, requete.MotifAbsenceId, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
