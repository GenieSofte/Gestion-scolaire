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

/// <summary>Implémentation locale (SQLite) d'IEcheancierRepository.</summary>
public sealed class ServiceEcheanciersLocal : IEcheancierRepository
{
    public async Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEcheancierRepository(contexte);
        var echeanciers = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return echeanciers.Select(e => new EcheancierApiDto(
            e.Id, e.EleveId, e.TypeFraisId, e.PeriodeFraisId, e.MontantTotal, e.Echeance, e.MontantPaye, e.Solde, (StatutEcheancierApi)e.Statut,
            e.MontantReduction, e.MotifReduction)).ToList();
    }

    /// <summary>Refuse désormais un type/période de frais archivé (2026-10-06, audit dédié) — même
    /// garde-fou que CreerEcheancierHandler côté serveur, jusqu'ici absent de ce miroir hors-ligne.
    /// Refuse aussi désormais un 2e échéancier pour le même élève × type × période (2026-10-12, bug
    /// réel signalé : chaque nouvelle assignation s'ajoutait aux précédentes et dépassait
    /// silencieusement le tarif de la grille pour cette période) — même garde-fou que
    /// CreerEcheancierHandler, là aussi jusqu'ici absent de ce miroir hors-ligne.</summary>
    public async Task<Guid> CreerEcheancierAsync(CreerEcheancierApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EcheancierCreer, GardeDroits.MessageRefus("créer un échéancier"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();

        var typeFrais = await new LocalTypeFraisRepository(contexte).ObtenirParIdAsync(requete.TypeFraisId, ct);
        if (typeFrais is not null && typeFrais.EstSupprime)
            throw new DomainException($"« {typeFrais.Nom} » a été archivé et ne peut plus être utilisé.");

        var periodeFrais = await new LocalPeriodeFraisRepository(contexte).ObtenirParIdAsync(requete.PeriodeFraisId, ct);
        if (periodeFrais is not null && periodeFrais.EstSupprime)
            throw new DomainException($"« {periodeFrais.Libelle} » a été archivée et ne peut plus être utilisée.");

        var repository = new LocalEcheancierRepository(contexte);
        var echeanciersExistants = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);
        if (echeanciersExistants.Any(e => e.EleveId == requete.EleveId && e.TypeFraisId == requete.TypeFraisId && e.PeriodeFraisId == requete.PeriodeFraisId))
            throw new DomainException("Un échéancier existe déjà pour cet élève, ce type de frais et cette période. Modifiez-le plutôt que d'en créer un second.");

        var echeancier = new Echeancier(
            ConfigurationClient.Actuelle.EtablissementId, requete.EleveId, requete.TypeFraisId, requete.PeriodeFraisId,
            requete.MontantTotal, requete.Echeance, requete.MontantReduction, requete.MotifReduction);

        repository.Ajouter(echeancier);
        await contexte.SaveChangesAsync(ct);

        return echeancier.Id;
    }

    /// <summary>Modifie un échéancier existant — refusé dès qu'un paiement a été enregistré, même
    /// partiel (voir Echeancier.Modifier).</summary>
    public async Task ModifierEcheancierAsync(Guid id, ModifierEcheancierApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EcheancierModifier, GardeDroits.MessageRefus("modifier un échéancier"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEcheancierRepository(contexte);

        var echeancier = await repository.ObtenirParIdAsync(id, ConfigurationClient.Actuelle.EtablissementId, ct);
        if (echeancier is null)
            throw new DomainException("Échéancier introuvable.");

        echeancier.Modifier(requete.MontantTotal, requete.Echeance, requete.MontantReduction, requete.MotifReduction, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Point 13.1 de l'audit (assignation multi-périodes) — même permission que
    /// la création simple ("echeancier.creer", même opération, juste groupée), transactionnelle
    /// (tout ou rien) : toutes les périodes sont validées avant qu'aucun Echeancier ne soit créé,
    /// mêmes gardes que CreerEcheancierAsync ci-dessus, une fois par période.</summary>
    public async Task<IReadOnlyList<Guid>> CreerEcheanciersAsync(CreerEcheanciersApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EcheancierCreer, GardeDroits.MessageRefus("assigner des frais sur plusieurs périodes"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var typeFrais = await new LocalTypeFraisRepository(contexte).ObtenirParIdAsync(requete.TypeFraisId, ct);
        if (typeFrais is not null && typeFrais.EstSupprime)
            throw new DomainException($"« {typeFrais.Nom} » a été archivé et ne peut plus être utilisé.");

        var repository = new LocalEcheancierRepository(contexte);
        var echeanciersExistants = await repository.ObtenirTousAsync(etablissementId, ct);
        var periodesRepository = new LocalPeriodeFraisRepository(contexte);
        var periodesDejaVues = new HashSet<Guid>();
        var periodesValidees = new List<(Guid PeriodeFraisId, DateTime? Echeance)>();

        foreach (var item in requete.Periodes)
        {
            if (!periodesDejaVues.Add(item.PeriodeFraisId))
                throw new DomainException("Une même période ne peut pas être sélectionnée deux fois.");

            var periodeFrais = await periodesRepository.ObtenirParIdAsync(item.PeriodeFraisId, ct);
            if (periodeFrais is not null && periodeFrais.EstSupprime)
                throw new DomainException($"« {periodeFrais.Libelle} » a été archivée et ne peut plus être utilisée.");

            if (echeanciersExistants.Any(e => e.EleveId == requete.EleveId && e.TypeFraisId == requete.TypeFraisId && e.PeriodeFraisId == item.PeriodeFraisId))
                throw new DomainException($"Un échéancier existe déjà pour « {periodeFrais?.Libelle} ». Modifiez-le plutôt que d'en créer un second.");

            periodesValidees.Add((item.PeriodeFraisId, item.Echeance));
        }

        var idsCrees = new List<Guid>();
        foreach (var (periodeFraisId, echeance) in periodesValidees)
        {
            var echeancier = new Echeancier(
                etablissementId, requete.EleveId, requete.TypeFraisId, periodeFraisId, requete.MontantTotal, echeance,
                requete.MontantReduction, requete.MotifReduction);
            repository.Ajouter(echeancier);
            idsCrees.Add(echeancier.Id);
        }

        await contexte.SaveChangesAsync(ct);

        return idsCrees;
    }

    /// <summary>Point 13.2 de l'audit (traçabilité, historique) — même calcul que
    /// ObtenirAssignationsParEleveHandler côté serveur : une ligne par élève ACTIF, y
    /// compris ceux n'ayant encore reçu aucune assignation (NombreAssignations=0).</summary>
    public async Task<IReadOnlyList<AssignationEleveApiDto>> ObtenirAssignationsParEleveAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var eleves = await new LocalEleveRepository(contexte).ObtenirTousAsync(etablissementId, ct);
        var echeanciers = await new LocalEcheancierRepository(contexte).ObtenirTousAsync(etablissementId, ct);
        var nombreParEleve = echeanciers.GroupBy(e => e.EleveId).ToDictionary(g => g.Key, g => g.Count());

        return eleves
            .Where(e => e.Actif)
            .Select(e => new AssignationEleveApiDto(e.Id, nombreParEleve.GetValueOrDefault(e.Id, 0)))
            .ToList();
    }
}
