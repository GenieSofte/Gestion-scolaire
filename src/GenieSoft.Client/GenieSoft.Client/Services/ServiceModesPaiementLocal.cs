using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IModePaiementRepository. Vérification d'unicité et
/// archivage ajoutés le 2026-10-07 (audit dédié à "Enregistrer un paiement") — même raisonnement,
/// mêmes messages que CreerModePaiementHandler/ArchiverModePaiementHandler côté serveur.</summary>
public sealed class ServiceModesPaiementLocal : IModePaiementRepository
{
    public async Task<IReadOnlyList<ModePaiementApiDto>> ObtenirModesPaiementAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalModePaiementRepository(contexte);
        var modes = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return modes.Select(m => new ModePaiementApiDto(m.Id, m.Code, m.Libelle, m.Systeme, m.EtablissementId, m.EstSupprime)).ToList();
    }

    public async Task<Guid> CreerModePaiementAsync(CreerModePaiementApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.ModePaiementCreer, GardeDroits.MessageRefus("créer un mode de paiement"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalModePaiementRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var existants = await repository.ObtenirTousAsync(etablissementId, ct);
        var libelleNormalise = NormaliserLibelle(requete.Libelle);
        if (existants.Any(m => !m.EstSupprime && NormaliserLibelle(m.Libelle) == libelleNormalise))
            throw new DomainException($"Un mode de paiement nommé « {requete.Libelle.Trim()} » existe déjà.");

        var mode = new ModePaiement(requete.Code, requete.Libelle, systeme: false, etablissementId);

        repository.Ajouter(mode);
        await contexte.SaveChangesAsync(ct);

        return mode.Id;
    }

    public async Task ArchiverModePaiementAsync(Guid id, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.ModePaiementArchiver, GardeDroits.MessageRefus("archiver un mode de paiement"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalModePaiementRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var mode = await repository.ObtenirParIdAsync(id, ct);
        if (mode is null || (!mode.Systeme && mode.EtablissementId != etablissementId))
            throw new DomainException("Mode de paiement introuvable.");
        if (mode.Systeme)
            throw new DomainException($"« {mode.Libelle} » est un mode de paiement fourni par GénieSchool et ne peut pas être archivé.");

        mode.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    private static string NormaliserLibelle(string libelle) => string.Join(' ', libelle.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
}
