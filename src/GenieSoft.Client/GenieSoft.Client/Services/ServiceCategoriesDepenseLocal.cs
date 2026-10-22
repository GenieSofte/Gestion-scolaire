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

/// <summary>Implémentation locale (SQLite) d'ICategorieDepenseRepository. Même raisonnement, mêmes
/// messages que CreerCategorieDepenseHandler/ArchiverCategorieDepenseHandler côté serveur.</summary>
public sealed class ServiceCategoriesDepenseLocal : ICategorieDepenseRepository
{
    public async Task<IReadOnlyList<CategorieDepenseApiDto>> ObtenirCategoriesDepenseAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalCategorieDepenseRepository(contexte);
        var categories = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return categories.Select(c => new CategorieDepenseApiDto(c.Id, c.Nom, c.Systeme, c.EtablissementId, c.EstSupprime)).ToList();
    }

    public async Task<Guid> CreerCategorieDepenseAsync(CreerCategorieDepenseApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CategorieDepenseCreer, GardeDroits.MessageRefus("créer une catégorie de dépense"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalCategorieDepenseRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var existantes = await repository.ObtenirTousAsync(etablissementId, ct);
        var nomNormalise = NormaliserNom(requete.Nom);
        if (existantes.Any(c => !c.EstSupprime && NormaliserNom(c.Nom) == nomNormalise))
            throw new DomainException($"Une catégorie de dépense nommée « {requete.Nom.Trim()} » existe déjà.");

        var categorie = new CategorieDepense(requete.Nom, systeme: false, etablissementId);

        repository.Ajouter(categorie);
        await contexte.SaveChangesAsync(ct);

        return categorie.Id;
    }

    public async Task ArchiverCategorieDepenseAsync(Guid id, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CategorieDepenseArchiver, GardeDroits.MessageRefus("archiver une catégorie de dépense"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalCategorieDepenseRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;

        var categorie = await repository.ObtenirParIdAsync(id, ct);
        if (categorie is null || (!categorie.Systeme && categorie.EtablissementId != etablissementId))
            throw new DomainException("Catégorie de dépense introuvable.");
        if (categorie.Systeme)
            throw new DomainException($"« {categorie.Nom} » est une catégorie fournie par GénieSchool et ne peut pas être archivée.");

        categorie.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    private static string NormaliserNom(string nom) => string.Join(' ', nom.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
}
