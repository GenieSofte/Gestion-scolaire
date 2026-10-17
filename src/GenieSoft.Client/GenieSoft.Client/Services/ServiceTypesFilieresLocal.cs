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

/// <summary>Implémentation locale (SQLite) d'ITypeFiliereRepository (Client.Services).</summary>
public sealed class ServiceTypesFilieresLocal : ITypeFiliereRepository
{
    public async Task<IReadOnlyList<TypeFiliereApiDto>> ObtenirTypesFilieresAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeFiliereRepository(contexte);
        var types = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return types.Select(t => new TypeFiliereApiDto(t.Id, t.Code, t.Nom, t.Systeme)).ToList();
    }

    public async Task<Guid> CreerTypeFiliereAsync(CreerTypeFiliereApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.TypeFiliereCreer, GardeDroits.MessageRefus("créer un type de filière"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeFiliereRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        ReglesFiliere.ValiderTypeFiliere(requete.Code, requete.Nom,
            (await repository.ObtenirTousAsync(etablissementId, ct)).Select(t => new TypeFiliereExistant(t.Code, t.Nom, t.Systeme)).ToList()).LeverSiInvalide();

        var code = TexteNormalise.Nettoyer(requete.Code).ToUpperInvariant();
        var nom = TexteNormalise.Nettoyer(requete.Nom);
        var type = new TypeFiliere(code, nom, systeme: false, etablissementId);

        repository.Ajouter(type);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(TypeFiliere), type.Id,
            new Dictionary<string, object?> { ["Code"] = code, ["Nom"] = nom }, module: ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);

        return type.Id;
    }
}
