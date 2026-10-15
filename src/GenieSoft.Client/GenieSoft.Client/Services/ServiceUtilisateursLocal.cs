using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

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

        // Le mot de passe temporaire n'est JAMAIS consigné (RAPPORT.md §102) : seuls l'identifiant, le nom et le rôle le sont.
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, nameof(Utilisateur), utilisateur.Id,
            $"Utilisateur={requete.NomUtilisateur};Nom={requete.NomComplet};Role={role.Nom}", module: ModulesAudit.Utilisateur);
        await contexte.SaveChangesAsync(ct);

        return new CreerUtilisateurResultat(utilisateur.Id, motDePasseTemporaire);
    }

    private const string VerificationImpossible = "Le changement n'a pas pu être vérifié sur ce poste. Reconnectez-vous et réessayez.";

    /// <summary>Miroir local de ChangerMonMotDePasseHandler (Application), qui avait des protections que ce service n'avait pas (RAPPORT.md §102, lot 1A) :
    /// règles du nouveau mot de passe (<see cref="ReglesMotDePasse"/>, la même qu'au formulaire, à la première connexion et à l'amorçage) ; un mauvais mot de passe
    /// actuel compte comme un échec de connexion — MÊME compteur, MÊME seuil, MÊME blocage (<see cref="PolitiqueVerrouillageCompte"/>), annoncés à l'utilisateur ;
    /// un nouveau mot de passe identique à l'ancien est refusé (comparé en clair : deux hashes salés ne sont jamais égaux) ; l'opération est tracée dans la même
    /// transaction, sans le moindre secret.
    /// Les règles du NOUVEAU mot de passe sont jugées avant la vérification de l'ancien : un mot de passe refusé ne consomme pas d'essai.</summary>
    public async Task ChangerMonMotDePasseAsync(ChangerMotDePasseApiRequest requete, CancellationToken ct)
    {
        var utilisateurId = SessionUtilisateur.UtilisateurId ?? throw new DomainException(VerificationImpossible);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalUtilisateurRepository(contexte);
        var utilisateur = await repository.ObtenirParIdAsync(utilisateurId, ConfigurationClient.Actuelle.EtablissementId, ct);
        if (utilisateur is null || !utilisateur.Actif)
        {
            throw new DomainException(VerificationImpossible);
        }

        var maintenant = DateTime.UtcNow;
        if (utilisateur.EstVerrouille(maintenant))
        {
            throw new DomainException(MessageBlocage(utilisateur.VerrouilleJusquA));
        }

        if (string.IsNullOrEmpty(requete.MotDePasseActuel))
        {
            throw new DomainException("Saisissez votre mot de passe actuel.");
        }

        ReglesMotDePasse.Valider(requete.NouveauMotDePasse, requete.MotDePasseActuel, utilisateur.NomUtilisateur).LeverSiInvalide();

        var hasher = new LocalPasswordHasher();
        if (!hasher.Verifier(requete.MotDePasseActuel, utilisateur.MotDePasseHash))
        {
            utilisateur.EnregistrerEchecConnexion(maintenant, PolitiqueVerrouillageCompte.SeuilTentatives, PolitiqueVerrouillageCompte.DureeVerrouillage);
            await contexte.SaveChangesAsync(ct);

            if (utilisateur.EstVerrouille(maintenant))
            {
                throw new DomainException(MessageBlocage(utilisateur.VerrouilleJusquA));
            }

            var restants = Math.Max(0, PolitiqueVerrouillageCompte.SeuilTentatives - utilisateur.TentativesEchec);
            throw new DomainException(
                $"Le mot de passe actuel est incorrect. Il vous reste {restants} {(restants > 1 ? "essais" : "essai")} avant un blocage de {PolitiqueVerrouillageCompte.DureeVerrouillage.TotalMinutes:0} minutes.");
        }

        utilisateur.ChangerMotDePasse(hasher.Hacher(requete.NouveauMotDePasse), maintenant);
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.ChangementMotDePasse, nameof(Utilisateur), utilisateur.Id,
            $"Utilisateur={utilisateur.NomUtilisateur}", module: ModulesAudit.Utilisateur);
        await contexte.SaveChangesAsync(ct);
    }

    private static string MessageBlocage(DateTime? fin) => fin is { } f
        ? $"Trop d'essais. Le changement est bloqué jusqu'à {f.ToLocalTime():HH:mm}."
        : "Trop d'essais. Le changement est bloqué pour quelques minutes.";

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
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.ReinitialisationMotDePasse, nameof(Utilisateur), utilisateur.Id,
            $"Utilisateur={utilisateur.NomUtilisateur}", module: ModulesAudit.Utilisateur);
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

        JournalAuditDecisions.Ajouter(contexte, actif ? ActionsAudit.ActivationCompte : ActionsAudit.DesactivationCompte, nameof(Utilisateur), utilisateur.Id,
            $"Utilisateur={utilisateur.NomUtilisateur}", module: ModulesAudit.Utilisateur);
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
        var anciensNoms = new List<string>();
        foreach (var roleExistant in rolesExistants)
        {
            var ancienRole = await repositoryRoles.ObtenirParIdAsync(roleExistant.RoleId, ct);
            anciensNoms.Add(ancienRole?.Nom ?? "?");
            repositoryUtilisateurRoles.Retirer(roleExistant);
        }

        repositoryUtilisateurRoles.Ajouter(
            new UtilisateurRole(ConfigurationClient.Actuelle.EtablissementId, utilisateurId, roleId, rolePrincipal: true, SessionUtilisateur.UtilisateurId));

        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.ChangementRole, nameof(Utilisateur), utilisateur.Id,
            $"Utilisateur={utilisateur.NomUtilisateur};Role={role.Nom}",
            anciensNoms.Count == 0 ? null : $"Utilisateur={utilisateur.NomUtilisateur};Role={string.Join(", ", anciensNoms)}", ModulesAudit.Utilisateur);
        await contexte.SaveChangesAsync(ct);
    }
}
