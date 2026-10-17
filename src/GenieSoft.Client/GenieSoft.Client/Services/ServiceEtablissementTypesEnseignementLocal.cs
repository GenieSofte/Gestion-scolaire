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

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IEtablissementTypeEnseignementRepository.</summary>
public sealed class ServiceEtablissementTypesEnseignementLocal : IEtablissementTypeEnseignementRepository
{
    public async Task<IReadOnlyList<TypeEnseignementActifApiDto>> ObtenirTypesEnseignementActifsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEtablissementTypeEnseignementActifRepository(contexte);
        var typesActifs = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return typesActifs.Select(t => new TypeEnseignementActifApiDto(t.Id, (TypeEnseignementApi)t.TypeEnseignement, t.DateActivation)).ToList();
    }

    public async Task<Guid> ActiverTypeEnseignementAsync(ActiverTypeEnseignementApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EtablissementTypeEnseignementCreer,
            "Seul un administrateur peut activer un type d'enseignement. Demandez-lui de le faire.");

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var typeEnseignement = (TypeEnseignement)requete.TypeEnseignement;

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEtablissementTypeEnseignementActifRepository(contexte);

        var existant = await repository.ObtenirParTypeAsync(etablissementId, typeEnseignement, ct);
        if (existant is not null)
            throw new DomainException($"Le type d'enseignement « {typeEnseignement} » est déjà activé pour cet établissement.");

        var activation = new EtablissementTypeEnseignementActif(etablissementId, typeEnseignement, DateTime.UtcNow);

        repository.Ajouter(activation);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.ActivationTypeEnseignement, nameof(EtablissementTypeEnseignementActif), activation.Id,
            new Dictionary<string, object?> { ["Type"] = typeEnseignement.ToString() });
        await contexte.SaveChangesAsync(ct);

        return activation.Id;
    }
}
