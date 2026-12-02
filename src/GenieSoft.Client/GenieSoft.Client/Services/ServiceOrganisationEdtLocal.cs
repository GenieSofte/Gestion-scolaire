using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>Organisation de l'emploi du temps de l'école (RAPPORT.md §163) : le même toute l'année, ou différent chaque semaine.
/// Null = jamais choisi : l'écran déduit alors le mode des périodes saisies, comme avant ce réglage.</summary>
public interface IServiceOrganisationEdt
{
    Task<bool?> ObtenirAsync(CancellationToken ct);

    Task DefinirAsync(bool hebdomadaire, CancellationToken ct);
}

public sealed class ServiceOrganisationEdtLocal : IServiceOrganisationEdt
{
    public async Task<bool?> ObtenirAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = await new LocalEtablissementRepository(contexte).ObtenirParIdAsync(ConfigurationClient.Actuelle.EtablissementId, ct);
        return etablissement?.EmploiDuTempsHebdomadaire;
    }

    /// <summary>Droit etablissement.modifier, comme les autres règles ; avant/après au journal d'audit. Ne supprime aucun cours.</summary>
    public async Task DefinirAsync(bool hebdomadaire, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EtablissementModifier, GardeDroits.MessageRefus("changer l'organisation de l'emploi du temps"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = await new LocalEtablissementRepository(contexte).ObtenirParIdAsync(ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Établissement introuvable en local — synchronisez d'abord.");

        var avant = etablissement.EmploiDuTempsHebdomadaire;
        if (!etablissement.DefinirOrganisationEmploiDuTemps(hebdomadaire, DateTime.UtcNow)) return;

        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(Domain.Entities.Etablissement), etablissement.Id,
            new Dictionary<string, object?> { ["EmploiDuTemps"] = Libelle(hebdomadaire) },
            new Dictionary<string, object?> { ["EmploiDuTemps"] = avant is { } a ? Libelle(a) : "Non choisi" }, ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);
    }

    public static string Libelle(bool hebdomadaire) => hebdomadaire ? "Différent chaque semaine" : "Le même toute l'année";
}
