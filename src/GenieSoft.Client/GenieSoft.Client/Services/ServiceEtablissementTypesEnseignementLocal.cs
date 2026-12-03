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

        var existants = await repository.ObtenirTousAsync(etablissementId, ct);
        if (EtablissementTypeEnseignementActif.MotifRefus(existants, typeEnseignement) is { } motif)
            throw new DomainException(motif);

        var activation = new EtablissementTypeEnseignementActif(etablissementId, typeEnseignement, DateTime.UtcNow);

        repository.Ajouter(activation);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.ActivationTypeEnseignement, nameof(EtablissementTypeEnseignementActif), activation.Id,
            new Dictionary<string, object?> { ["Type"] = typeEnseignement.ToString() });
        await contexte.SaveChangesAsync(ct);

        return activation.Id;
    }

    public async Task<int> ConserverSeulAsync(TypeEnseignementApi garde, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EtablissementTypeEnseignementCreer,
            "Seul un administrateur peut choisir le type d'enseignement de l'école. Demandez-lui de le faire.");

        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEtablissementTypeEnseignementActifRepository(contexte);
        var actifs = await repository.ObtenirTousAsync(etablissementId, ct);
        var typeGarde = (TypeEnseignement)garde;
        if (!actifs.Any(a => a.TypeEnseignement == typeGarde))
            throw new DomainException($"L'{EtablissementTypeEnseignementActif.Libelle(typeGarde)} n'est pas activé pour cette école : il ne peut pas être gardé.");

        var aRetirer = actifs.Where(a => a.TypeEnseignement != typeGarde).ToList();
        foreach (var activation in aRetirer)
            activation.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        if (aRetirer.Count == 0) return 0;

        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.ActivationTypeEnseignement, nameof(EtablissementTypeEnseignementActif), aRetirer[0].Id,
            new Dictionary<string, object?> { ["TypeGarde"] = typeGarde.ToString(), ["Retires"] = aRetirer.Count });
        await contexte.SaveChangesAsync(ct);
        return aRetirer.Count;
    }
}
