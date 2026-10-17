using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Regles;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IStatutEnseignantRepository, en remplacement de ServiceStatutsEnseignants (HTTP).</summary>
public sealed class ServiceStatutsEnseignantsLocal : IStatutEnseignantRepository
{
    public async Task<IReadOnlyList<StatutEnseignantApiDto>> ObtenirStatutsEnseignantsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalStatutEnseignantRepository(contexte);
        var statuts = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return statuts.Select(s => new StatutEnseignantApiDto(s.Id, s.Code, s.Libelle, s.Systeme)).ToList();
    }

    public async Task<Guid> CreerStatutEnseignantAsync(CreerStatutEnseignantApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.StatutEnseignantCreer, GardeDroits.MessageRefus("créer un statut d'enseignant"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalStatutEnseignantRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        ReglesStatut.Valider(requete.Libelle,
            (await repository.ObtenirTousAsync(etablissementId, ct)).Select(s => new StatutExistant(s.Code, s.Libelle, s.Systeme)).ToList(),
            "Vacataire").LeverSiInvalide();

        var libelle = TexteNormalise.Nettoyer(requete.Libelle);
        var statut = new StatutEnseignant(requete.Code, libelle, systeme: false, etablissementId);

        repository.Ajouter(statut);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(StatutEnseignant), statut.Id,
            new Dictionary<string, object?> { ["Code"] = statut.Code, ["Libelle"] = libelle }, module: ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);

        return statut.Id;
    }
}
