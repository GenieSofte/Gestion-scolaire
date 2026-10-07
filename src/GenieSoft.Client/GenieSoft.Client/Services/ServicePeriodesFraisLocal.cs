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

/// <summary>Implémentation locale (SQLite) d'IPeriodeFraisRepository (Client.Services).
/// Vérification d'unicité et archivage ajoutés le 2026-10-06, même raisonnement que
/// ServiceTypesFraisLocal.</summary>
public sealed class ServicePeriodesFraisLocal : IPeriodeFraisRepository
{
    public async Task<IReadOnlyList<PeriodeFraisApiDto>> ObtenirPeriodesFraisAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPeriodeFraisRepository(contexte);
        var periodes = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return periodes.Select(p => new PeriodeFraisApiDto(p.Id, p.Code, p.Libelle, p.Systeme, p.EtablissementId, p.EstSupprime)).ToList();
    }

    public async Task<Guid> CreerPeriodeFraisAsync(CreerPeriodeFraisApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPeriodeFraisRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var existantes = await repository.ObtenirTousAsync(etablissementId, ct);
        var libelleNormalise = NormaliserLibelle(requete.Libelle);
        if (existantes.Any(p => !p.EstSupprime && NormaliserLibelle(p.Libelle) == libelleNormalise))
            throw new DomainException($"Une période de frais nommée « {requete.Libelle.Trim()} » existe déjà.");

        var periode = new PeriodeFrais(requete.Code, requete.Libelle, systeme: false, etablissementId);

        repository.Ajouter(periode);
        await contexte.SaveChangesAsync(ct);

        return periode.Id;
    }

    public async Task ArchiverPeriodeFraisAsync(Guid id, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPeriodeFraisRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var periode = await repository.ObtenirParIdAsync(id, ct);
        if (periode is null || (!periode.Systeme && periode.EtablissementId != etablissementId))
            throw new DomainException("Période de frais introuvable.");
        if (periode.Systeme)
            throw new DomainException($"« {periode.Libelle} » est une période de frais fournie par GénieSoft et ne peut pas être archivée.");

        periode.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    private static string NormaliserLibelle(string libelle) => string.Join(' ', libelle.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
}
