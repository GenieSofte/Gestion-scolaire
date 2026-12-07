using GenieSoft.Domain.Regles;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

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
            e.MontantReduction, e.MotifReduction, e.AnneeScolaireId, e.NetDu, e.Etat)).ToList();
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

        var anneeId = await ResoudreAnneeAsync(contexte, requete.AnneeScolaireId, ct);
        var repository = new LocalEcheancierRepository(contexte);
        var echeanciersExistants = await repository.ObtenirParEleveAsync(requete.EleveId, ConfigurationClient.Actuelle.EtablissementId, ct);
        if (Echeancier.MotifDoublon(echeanciersExistants, requete.EleveId, requete.TypeFraisId, requete.PeriodeFraisId, anneeId, typeFrais is { Recurrent: false }) is { } doublon)
            throw new DomainException(doublon);

        var echeancier = new Echeancier(
            ConfigurationClient.Actuelle.EtablissementId, requete.EleveId, requete.TypeFraisId, requete.PeriodeFraisId, anneeId,
            requete.MontantTotal, requete.Echeance ?? await DateLimiteAsync(contexte, requete.TypeFraisId, requete.PeriodeFraisId, anneeId, ct),
            requete.MontantReduction, requete.MotifReduction,
            Echeancier.IdentifiantLibre(echeanciersExistants, ConfigurationClient.Actuelle.EtablissementId, requete.EleveId, requete.TypeFraisId, requete.PeriodeFraisId, anneeId, typeFrais is { Recurrent: false }));

        DroitsFrais.Exiger(GardeDroits.Autorise, echeancier, avant: null);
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

        var avant = TermesFrais.De(echeancier);
        echeancier.Modifier(requete.MontantTotal, requete.Echeance, requete.MontantReduction, requete.MotifReduction, DateTime.UtcNow);
        DroitsFrais.Exiger(GardeDroits.Autorise, echeancier, avant); // même règle que le serveur : refus immédiat, pas à la synchronisation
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

        var anneeId = await ResoudreAnneeAsync(contexte, requete.AnneeScolaireId, ct);
        var repository = new LocalEcheancierRepository(contexte);
        var echeanciersExistants = await repository.ObtenirParEleveAsync(requete.EleveId, etablissementId, ct);
        // Un type payé une seule fois par an : un seul échéancier par élève ET par année scolaire, quelle que soit la période (§152, §153).
        if (typeFrais is { Recurrent: false })
        {
            if (requete.Periodes.Count > 1)
                throw new DomainException($"« {typeFrais.Nom} » se paie une seule fois par an : choisissez une seule période.");
            if (echeanciersExistants.Any(e => e.TypeFraisId == requete.TypeFraisId && e.AnneeScolaireId == anneeId && !e.EstSupprime))
                throw new DomainException($"Cet élève a déjà un échéancier « {typeFrais.Nom} » cette année scolaire, et il se paie une seule fois par an. Modifiez-le plutôt que d'en créer un second.");
        }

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

            if (Echeancier.MotifDoublon(echeanciersExistants, requete.EleveId, requete.TypeFraisId, item.PeriodeFraisId, anneeId, typeAnnuel: false) is not null)
                throw new DomainException($"Un échéancier existe déjà pour « {periodeFrais?.Libelle} » cette année scolaire. Modifiez-le plutôt que d'en créer un second.");

            periodesValidees.Add((item.PeriodeFraisId, item.Echeance));
        }

        var idsCrees = new List<Guid>();
        foreach (var (periodeFraisId, echeance) in periodesValidees)
        {
            var echeancier = new Echeancier(
                etablissementId, requete.EleveId, requete.TypeFraisId, periodeFraisId, anneeId, requete.MontantTotal,
                echeance ?? await DateLimiteAsync(contexte, requete.TypeFraisId, periodeFraisId, anneeId, ct),
                requete.MontantReduction, requete.MotifReduction,
                Echeancier.IdentifiantLibre(echeanciersExistants, etablissementId, requete.EleveId, requete.TypeFraisId, periodeFraisId, anneeId, typeFrais is { Recurrent: false }));
            DroitsFrais.Exiger(GardeDroits.Autorise, echeancier, avant: null);
            repository.Ajouter(echeancier);
            idsCrees.Add(echeancier.Id);
        }

        await contexte.SaveChangesAsync(ct);

        return idsCrees;
    }

    /// <summary>Année du nouvel échéancier (RAPPORT.md §153) : celle demandée, sinon l'année active de l'école (même règle que le serveur,
    /// AnneeEcheancier). Aucun écran n'a à la passer : l'assignation se fait toujours sur l'année en cours.</summary>
    private static async Task<Guid> ResoudreAnneeAsync(GenieSoftLocalDbContext contexte, Guid? demandee, CancellationToken ct)
    {
        if (demandee is { } id && id != Guid.Empty)
            return id;
        var annees = await new LocalAnneeScolaireRepository(contexte).ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);
        return AnneeScolaire.Active(annees, DateTime.UtcNow)?.Id
               ?? throw new DomainException("Aucune année scolaire n'est définie : créez-en une avant d'assigner des frais.");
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

    /// <summary>Finances, Travail 1d : sans date saisie, le frais reçoit la date limite définie pour son type, sa période et son année.
    /// Elle est copiée : la changer ensuite ne touche pas ce frais.</summary>
    private static async Task<DateTime?> DateLimiteAsync(GenieSoftLocalDbContext contexte, Guid typeFraisId, Guid periodeFraisId, Guid anneeId, CancellationToken ct) =>
        await contexte.EcheancesFrais
            .Where(e => e.TypeFraisId == typeFraisId && e.PeriodeFraisId == periodeFraisId && e.AnneeScolaireId == anneeId && !e.EstSupprime)
            .Select(e => (DateTime?)e.DateLimite)
            .FirstOrDefaultAsync(ct);
}
