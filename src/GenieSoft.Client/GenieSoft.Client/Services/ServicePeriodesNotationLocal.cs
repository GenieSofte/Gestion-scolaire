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

/// <summary>Implémentation locale (SQLite) d'IPeriodeNotationRepository.</summary>
public sealed class ServicePeriodesNotationLocal : IPeriodeNotationRepository
{
    public async Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPeriodeNotationRepository(contexte);
        var periodes = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return periodes.Select(p => new PeriodeNotationApiDto(p.Id, p.AnneeScolaireId, p.Nom, p.DateDebut, p.DateFin, p.Cloturee, p.EnCours)).ToList();
    }

    public async Task<Guid> CreerPeriodeNotationAsync(CreerPeriodeNotationApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPeriodeNotationRepository(contexte);
        var periode = new PeriodeNotation(
            ConfigurationClient.Actuelle.EtablissementId, requete.AnneeScolaireId, requete.Nom, requete.DateDebut, requete.DateFin);

        repository.Ajouter(periode);
        await contexte.SaveChangesAsync(ct);

        return periode.Id;
    }

    public async Task ModifierPeriodeNotationAsync(Guid periodeNotationId, ModifierPeriodeNotationApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPeriodeNotationRepository(contexte);
        var periode = await repository.ObtenirParIdAsync(periodeNotationId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Période de notation introuvable.");

        periode.Modifier(requete.Nom, requete.DateDebut, requete.DateFin, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ArchiverPeriodeNotationAsync(Guid periodeNotationId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalPeriodeNotationRepository(contexte);
        var periode = await repository.ObtenirParIdAsync(periodeNotationId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Période de notation introuvable.");

        periode.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
