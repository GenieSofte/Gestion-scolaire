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
/// l'authentification locale. Miroir de CreerUtilisateurHandler/
/// ReinitialiserMotDePasseHandler/ChangerStatutActifUtilisateurHandler
/// (Application) : même garantie offline-first que tout le reste du client.
/// </summary>
public sealed class ServiceUtilisateursLocal : IUtilisateurRepository
{
    public async Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalUtilisateurRepository(contexte);
        var utilisateurs = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        var repositoryRoles = new LocalRoleRepository(contexte);
        var roles = await repositoryRoles.ObtenirDisponiblesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);
        var nomsRoles = roles.ToDictionary(r => r.Id, r => r.Nom);

        var repositoryUtilisateurRoles = new LocalUtilisateurRoleRepository(contexte);
        var resultats = new List<UtilisateurApiDto>();
        foreach (var u in utilisateurs)
        {
            var rolesUtilisateur = await repositoryUtilisateurRoles.ObtenirParUtilisateurAsync(u.Id, ct);
            var rolePrincipal = rolesUtilisateur.FirstOrDefault(r => r.RolePrincipal) ?? rolesUtilisateur.FirstOrDefault();
            var roleId = rolePrincipal?.RoleId;
            var roleNom = roleId is { } id && nomsRoles.TryGetValue(id, out var nom) ? nom : null;

            resultats.Add(new UtilisateurApiDto(
                u.Id, u.NomUtilisateur, u.NomComplet, u.Actif,
                u.Telephone, u.Email, u.DerniereConnexion, u.TentativesEchec, u.VerrouilleJusquA,
                roleId, roleNom));
        }

        return resultats;
    }

    /// <summary>Miroir local de CreerUtilisateurHandler : le mot de passe temporaire est généré ici (jamais
    /// fourni par l'appelant, RAPPORT.md §62), DoitChangerMotDePasse posé à vrai dès la création. RoleId
    /// obligatoire et vérifié depuis le 2026-10-07 (audit RBAC) — même garantie offline-first que le reste.</summary>
    public async Task<CreerUtilisateurResultat> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalUtilisateurRepository(contexte);

        var existant = await repository.ObtenirParNomUtilisateurAsync(requete.NomUtilisateur, ConfigurationClient.Actuelle.EtablissementId, ct);
        if (existant is not null)
            throw new DomainException($"Le nom d'utilisateur « {requete.NomUtilisateur} » est déjà pris.");

        var repositoryRoles = new LocalRoleRepository(contexte);
        var role = await repositoryRoles.ObtenirParIdAsync(requete.RoleId, ct);
        if (role is null || (!role.Systeme && role.EtablissementId != ConfigurationClient.Actuelle.EtablissementId))
            throw new DomainException("Le rôle sélectionné est introuvable.");

        var hasher = new LocalPasswordHasher();
        var motDePasseTemporaire = new LocalGenerateurMotDePasse().Generer();
        var utilisateur = new Utilisateur(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.NomUtilisateur,
            hasher.Hacher(motDePasseTemporaire),
            requete.NomComplet,
            requete.Telephone,
            requete.Email,
            doitChangerMotDePasse: true);

        repository.Ajouter(utilisateur);
        new LocalUtilisateurRoleRepository(contexte).Ajouter(
            new UtilisateurRole(ConfigurationClient.Actuelle.EtablissementId, utilisateur.Id, requete.RoleId, rolePrincipal: true, SessionUtilisateur.UtilisateurId));
        await contexte.SaveChangesAsync(ct);

        return new CreerUtilisateurResultat(utilisateur.Id, motDePasseTemporaire);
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

    /// <summary>Miroir local de ReinitialiserMotDePasseHandler : génère un nouveau mot de passe temporaire,
    /// jamais fourni par l'appelant (RAPPORT.md §62).</summary>
    public async Task<string> ReinitialiserMotDePasseAsync(Guid utilisateurId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalUtilisateurRepository(contexte);
        var utilisateur = await repository.ObtenirParIdAsync(utilisateurId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Utilisateur introuvable.");

        var hasher = new LocalPasswordHasher();
        var motDePasseTemporaire = new LocalGenerateurMotDePasse().Generer();
        utilisateur.ReinitialiserMotDePasse(hasher.Hacher(motDePasseTemporaire), DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);

        return motDePasseTemporaire;
    }

    /// <summary>Miroir local de ChangerStatutActifUtilisateurHandler.</summary>
    public async Task ChangerStatutActifAsync(Guid utilisateurId, bool actif, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalUtilisateurRepository(contexte);
        var utilisateur = await repository.ObtenirParIdAsync(utilisateurId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Utilisateur introuvable.");

        if (actif)
            utilisateur.Activer(DateTime.UtcNow);
        else
            utilisateur.Desactiver(DateTime.UtcNow);

        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Miroir local de AssignerRoleUtilisateurHandler : un utilisateur n'a qu'un seul rôle
    /// principal à la fois, tout rôle déjà attribué est retiré avant d'ajouter le nouveau.</summary>
    public async Task AssignerRoleAsync(Guid utilisateurId, Guid roleId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalUtilisateurRepository(contexte);
        var utilisateur = await repository.ObtenirParIdAsync(utilisateurId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Utilisateur introuvable.");

        var repositoryRoles = new LocalRoleRepository(contexte);
        var role = await repositoryRoles.ObtenirParIdAsync(roleId, ct);
        if (role is null || (!role.Systeme && role.EtablissementId != ConfigurationClient.Actuelle.EtablissementId))
            throw new DomainException("Le rôle sélectionné est introuvable.");

        var repositoryUtilisateurRoles = new LocalUtilisateurRoleRepository(contexte);
        var rolesExistants = await repositoryUtilisateurRoles.ObtenirParUtilisateurAsync(utilisateurId, ct);
        foreach (var roleExistant in rolesExistants)
            repositoryUtilisateurRoles.Retirer(roleExistant);

        repositoryUtilisateurRoles.Ajouter(
            new UtilisateurRole(ConfigurationClient.Actuelle.EtablissementId, utilisateurId, roleId, rolePrincipal: true, SessionUtilisateur.UtilisateurId));

        await contexte.SaveChangesAsync(ct);
    }
}
