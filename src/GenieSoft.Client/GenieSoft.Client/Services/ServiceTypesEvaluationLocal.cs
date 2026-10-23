using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'ITypeEvaluationRepository.</summary>
public sealed class ServiceTypesEvaluationLocal : ITypeEvaluationRepository
{
    public async Task<IReadOnlyList<TypeEvaluationApiDto>> ObtenirTypesEvaluationAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeEvaluationRepository(contexte);
        var types = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return types.Select(t => new TypeEvaluationApiDto(t.Id, t.Code, t.Libelle, t.Systeme, t.Categorie)).ToList();
    }

    private static List<TypeEvaluationExistant> Existants(IEnumerable<TypeEvaluation> types) =>
        types.Select(t => new TypeEvaluationExistant(t.Id, t.Code, t.Libelle, t.Systeme)).ToList();

    /// <summary>Crée un type propre à l'établissement : droit <c>type_evaluation.creer</c>, règles du Domaine (code en majuscules, unique
    /// y compris face aux types fournis par GénieSchool ; libellé unique — RAPPORT.md §96), audit dans la même sauvegarde.</summary>
    public async Task<Guid> CreerTypeEvaluationAsync(CreerTypeEvaluationApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.TypeEvaluationCreer, GardeDroits.MessageRefus("créer un type d'évaluation"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeEvaluationRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        ReglesTypeEvaluation.Valider(requete.Code, requete.Libelle, Existants(await repository.ObtenirTousAsync(etablissementId, ct))).LeverSiInvalide();

        var code = ReglesTypeEvaluation.NormaliserCode(requete.Code);
        var libelle = TexteNormalise.Nettoyer(requete.Libelle);
        // Sans choix explicite, la catégorie est celle que le code laisse deviner (« COMP… » → Composition) : jamais « Autre » par
        // défaut quand on sait mieux, pour que la note compte dans la bonne composante du bulletin.
        var categorie = requete.Categorie ?? ReglesTypeEvaluation.SuggererCategorie(code);
        var type = new TypeEvaluation(code, libelle, systeme: false, etablissementId, categorie);

        repository.Ajouter(type);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(TypeEvaluation), type.Id,
            new Dictionary<string, object?> { ["Code"] = code, ["Libelle"] = libelle, ["Categorie"] = categorie.ToString() },
            module: ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);

        return type.Id;
    }

    public async Task ModifierTypeEvaluationAsync(Guid typeEvaluationId, ModifierTypeEvaluationApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.TypeEvaluationModifier, GardeDroits.MessageRefus("modifier un type d'évaluation"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeEvaluationRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var type = await repository.ObtenirParIdAsync(typeEvaluationId, ct);
        if (type is null || type.EtablissementId != etablissementId)
            throw new DomainException("Type d'évaluation introuvable.");

        // Seul le LIBELLÉ se renomme : le code d'un type ne change jamais une fois créé (il donnerait un autre sens aux
        // évaluations déjà saisies). Le code reçu est ignoré (RAPPORT.md §96, Phase 1).
        ReglesTypeEvaluation.Valider(null, requete.Libelle, Existants(await repository.ObtenirTousAsync(etablissementId, ct)),
            ignorerId: typeEvaluationId, verifierCode: false).LeverSiInvalide();

        var anciennes = new Dictionary<string, object?> { ["Code"] = type.Code, ["Libelle"] = type.Libelle, ["Categorie"] = type.Categorie.ToString() };
        var libelle = TexteNormalise.Nettoyer(requete.Libelle);
        type.Modifier(type.Code, libelle, DateTime.UtcNow);
        if (requete.Categorie is { } categorie)
            type.DefinirCategorie(categorie, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(TypeEvaluation), type.Id,
            new Dictionary<string, object?> { ["Code"] = type.Code, ["Libelle"] = libelle, ["Categorie"] = type.Categorie.ToString() },
            anciennes, ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ArchiverTypeEvaluationAsync(Guid typeEvaluationId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.TypeEvaluationArchiver, GardeDroits.MessageRefus("archiver un type d'évaluation"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalTypeEvaluationRepository(contexte);
        var type = await repository.ObtenirParIdAsync(typeEvaluationId, ct);
        if (type is null || type.EtablissementId != ConfigurationClient.Actuelle.EtablissementId)
            throw new DomainException("Type d'évaluation introuvable.");

        var dependants = await ServiceDependantsLocal.TypeEvaluationAsync(contexte, typeEvaluationId, ct);
        if (dependants.EstBloquant)
            throw new DomainException(dependants.MessageTypeEvaluation(type.Libelle));

        type.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Archivage, nameof(TypeEvaluation), type.Id, null,
            new Dictionary<string, object?> { ["Code"] = type.Code, ["Libelle"] = type.Libelle }, ModulesAudit.Academique);
        await contexte.SaveChangesAsync(ct);
    }
}
