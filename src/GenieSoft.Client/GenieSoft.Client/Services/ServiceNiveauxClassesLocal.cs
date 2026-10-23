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
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'INiveauClasseRepository, en remplacement de ServiceNiveauxClasses (HTTP).</summary>
public sealed class ServiceNiveauxClassesLocal : INiveauClasseRepository
{
    public async Task<IReadOnlyList<NiveauClasseApiDto>> ObtenirNiveauxClassesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalNiveauClasseRepository(contexte);
        var niveaux = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return niveaux.Select(n => new NiveauClasseApiDto(n.Id, n.Nom, (CycleApi)n.Cycle, (TypeExamenApi?)n.TypeExamenAssocie, n.ModeleBulletinId)).ToList();
    }

    private static List<NiveauExistant> Existants(IEnumerable<NiveauClasse> niveaux) =>
        niveaux.Select(n => new NiveauExistant(n.Id, n.Nom, n.Cycle)).ToList();

    private static IReadOnlyDictionary<string, object?> Valeurs(string nom, Cycle cycle, TypeExamen? examen) =>
        new Dictionary<string, object?> { ["Nom"] = nom, ["Cycle"] = cycle.ToString(), ["Examen"] = examen?.ToString() ?? "aucun" };

    /// <summary>Crée un niveau : droit <c>niveau_classe.creer</c>, règles du Domaine (nom unique dans son cycle, 20 niveaux au
    /// plus par cycle — RAPPORT.md §96), audit dans la même sauvegarde.</summary>
    public async Task<Guid> CreerNiveauClasseAsync(CreerNiveauClasseApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.NiveauClasseCreer, GardeDroits.MessageRefus("créer un niveau scolaire"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalNiveauClasseRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var cycle = (Cycle)requete.Cycle;

        ReglesNiveauClasse.Valider(requete.Nom, cycle, Existants(await repository.ObtenirTousAsync(etablissementId, ct))).LeverSiInvalide();

        var nom = TexteNormalise.Nettoyer(requete.Nom);
        var niveau = new NiveauClasse(etablissementId, nom, cycle, (TypeExamen?)requete.TypeExamenAssocie);

        repository.Ajouter(niveau);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(NiveauClasse), niveau.Id,
            Valeurs(nom, cycle, niveau.TypeExamenAssocie), module: ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);

        return niveau.Id;
    }

    public async Task ModifierNiveauClasseAsync(Guid niveauClasseId, ModifierNiveauClasseApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.NiveauClasseModifier, GardeDroits.MessageRefus("modifier un niveau scolaire"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalNiveauClasseRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var niveau = await repository.ObtenirParIdAsync(niveauClasseId, etablissementId, ct)
            ?? throw new DomainException("Niveau de classe introuvable.");

        ReglesNiveauClasse.Valider(requete.Nom, niveau.Cycle, Existants(await repository.ObtenirTousAsync(etablissementId, ct)),
            ignorerId: niveauClasseId).LeverSiInvalide();

        var anciennes = Valeurs(niveau.Nom, niveau.Cycle, niveau.TypeExamenAssocie);
        var nom = TexteNormalise.Nettoyer(requete.Nom);
        niveau.Modifier(nom, (TypeExamen?)requete.TypeExamenAssocie, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(NiveauClasse), niveau.Id,
            Valeurs(nom, niveau.Cycle, niveau.TypeExamenAssocie), anciennes, ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ArchiverNiveauClasseAsync(Guid niveauClasseId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.NiveauClasseArchiver, GardeDroits.MessageRefus("archiver un niveau scolaire"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalNiveauClasseRepository(contexte);
        var niveau = await repository.ObtenirParIdAsync(niveauClasseId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Niveau de classe introuvable.");

        var dependants = await ServiceDependantsLocal.NiveauAsync(contexte, niveauClasseId, ct);
        if (dependants.EstBloquant)
            throw new DomainException(dependants.MessageNiveau(niveau.Nom));

        niveau.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Archivage, nameof(NiveauClasse), niveau.Id, null,
            Valeurs(niveau.Nom, niveau.Cycle, niveau.TypeExamenAssocie), ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);
    }
}
