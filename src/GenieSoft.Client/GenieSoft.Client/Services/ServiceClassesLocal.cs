using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IClasseRepository, en remplacement de ServiceClasses (HTTP).</summary>
public sealed class ServiceClassesLocal : IClasseRepository
{
    public async Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalClasseRepository(contexte);
        var classes = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);
        if (await PerimetreSession.ObtenirAsync(contexte, ct) is { } perimetre)
            classes = classes.Where(c => perimetre.PeutVoirClasse(c.Id)).ToList();

        return classes.Select(c => new ClasseApiDto(
            c.Id, c.Nom, c.NiveauClasseId, c.FiliereId, c.AnneeScolaireId, c.Capacite,
            (CycleApi)c.Cycle, (TypeEnseignementApi)c.TypeEnseignement, c.Salle, c.EstSupprime)).ToList();
    }

    public async Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.ClasseCreer, GardeDroits.MessageRefus("créer une classe"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        await CoherenceLocale.VerifierClasseAsync(contexte, requete.NiveauClasseId, (Cycle)requete.Cycle, ct);
        await CoherenceLocale.VerifierNomClasseAsync(contexte, requete.AnneeScolaireId, requete.Nom, Guid.Empty, ct);
        var repository = new LocalClasseRepository(contexte);
        var classe = new Classe(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.Nom, requete.NiveauClasseId, requete.AnneeScolaireId,
            (Cycle)requete.Cycle, (TypeEnseignement)requete.TypeEnseignement, requete.FiliereId, requete.Capacite, requete.Salle);

        repository.Ajouter(classe);
        await contexte.SaveChangesAsync(ct);

        return classe.Id;
    }

    public async Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.ClasseModifier, GardeDroits.MessageRefus("modifier une classe"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalClasseRepository(contexte);
        var classe = await repository.ObtenirParIdAsync(classeId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Classe introuvable.");

        // Contrôle seulement si le cycle change : une ancienne classe mal rangée reste modifiable, et se corrige en choisissant le cycle de son niveau.
        if (classe.Cycle != (Cycle)requete.Cycle)
            await CoherenceLocale.VerifierClasseAsync(contexte, classe.NiveauClasseId, (Cycle)requete.Cycle, ct);
        // Contrôle seulement si le nom change : de deux anciennes classes en double, chacune reste modifiable le temps d'en renommer une.
        if (ReglesNomClasse.Cle(classe.Nom) != ReglesNomClasse.Cle(requete.Nom))
            await CoherenceLocale.VerifierNomClasseAsync(contexte, classe.AnneeScolaireId, requete.Nom, classe.Id, ct);
        classe.Modifier(requete.Nom, (Cycle)requete.Cycle, requete.Capacite, requete.Salle, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Archive (supprime logiquement) une classe (Point 7.5 de l'audit, mécanisme
    /// transverse Archiver/Réactiver — jusqu'ici Classe n'avait aucune commande Archiver/Réactiver).</summary>
    public async Task ArchiverClasseAsync(Guid classeId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.ClasseArchiver, GardeDroits.MessageRefus("archiver une classe"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalClasseRepository(contexte);
        var classe = await repository.ObtenirParIdAsync(classeId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Classe introuvable.");

        classe.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Annule l'archivage d'une classe. Même permission que l'archivage (voir
    /// CodesPermission.ClasseArchiver) : aucun rôle ne détient de permission séparée pour réactiver.</summary>
    public async Task ReactiverClasseAsync(Guid classeId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.ClasseArchiver, GardeDroits.MessageRefus("réactiver une classe"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalClasseRepository(contexte);
        var classe = await repository.ObtenirParIdAsync(classeId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Classe introuvable.");

        // Pendant l'archivage, une autre classe a pu prendre ce nom : on ne la double pas.
        if (classe.EstSupprime)
            await CoherenceLocale.VerifierNomClasseAsync(contexte, classe.AnneeScolaireId, classe.Nom, classe.Id, ct);
        classe.Restaurer(DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
