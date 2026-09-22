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

/// <summary>
/// Implémentation locale (SQLite) d'IUtilisateurRepository, en
/// remplacement de ServiceUtilisateurs (HTTP) — compose
/// LocalUtilisateurRepository, déjà construit à l'étape 5 pour
/// l'authentification locale. Miroir de CreerUtilisateurHandler
/// (Application) : vérifie l'unicité du nom d'utilisateur avant
/// construction, hache le mot de passe via LocalPasswordHasher.
/// </summary>
public sealed class ServiceUtilisateursLocal : IUtilisateurRepository
{
    public async Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalUtilisateurRepository(contexte);
        var utilisateurs = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return utilisateurs.Select(u => new UtilisateurApiDto(u.Id, u.NomUtilisateur, u.NomComplet, u.Actif)).ToList();
    }

    public async Task<Guid> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalUtilisateurRepository(contexte);

        var existant = await repository.ObtenirParNomUtilisateurAsync(requete.NomUtilisateur, ConfigurationClient.Actuelle.EtablissementId, ct);
        if (existant is not null)
            throw new DomainException($"Le nom d'utilisateur « {requete.NomUtilisateur} » est déjà pris.");

        var hasher = new LocalPasswordHasher();
        var utilisateur = new Utilisateur(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.NomUtilisateur,
            hasher.Hacher(requete.MotDePasse),
            requete.NomComplet);

        repository.Ajouter(utilisateur);
        await contexte.SaveChangesAsync(ct);

        return utilisateur.Id;
    }

    /// <summary>Miroir local de ChangerMotDePasseHandler (Application) : vérifie
    /// le mot de passe actuel via LocalPasswordHasher avant de le remplacer.</summary>
    public async Task ChangerMonMotDePasseAsync(ChangerMotDePasseApiRequest requete, CancellationToken ct)
    {
        var utilisateurId = SessionUtilisateur.UtilisateurId
            ?? throw new DomainException("Aucun utilisateur connecté — impossible de changer le mot de passe.");

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalUtilisateurRepository(contexte);
        var utilisateur = await repository.ObtenirParIdAsync(utilisateurId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Utilisateur introuvable.");

        var hasher = new LocalPasswordHasher();
        if (!hasher.Verifier(requete.MotDePasseActuel, utilisateur.MotDePasseHash))
            throw new DomainException("Le mot de passe actuel est incorrect.");

        utilisateur.ChangerMotDePasse(hasher.Hacher(requete.NouveauMotDePasse), DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
