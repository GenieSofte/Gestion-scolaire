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

        return utilisateurs.Select(u => new UtilisateurApiDto(
            u.Id, u.NomUtilisateur, u.NomComplet, u.Actif,
            u.Telephone, u.Email, u.DerniereConnexion, u.TentativesEchec, u.VerrouilleJusquA)).ToList();
    }

    /// <summary>Miroir local de CreerUtilisateurHandler : le mot de passe temporaire est généré ici (jamais
    /// fourni par l'appelant, RAPPORT.md §62), DoitChangerMotDePasse posé à vrai dès la création.</summary>
    public async Task<CreerUtilisateurResultat> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalUtilisateurRepository(contexte);

        var existant = await repository.ObtenirParNomUtilisateurAsync(requete.NomUtilisateur, ConfigurationClient.Actuelle.EtablissementId, ct);
        if (existant is not null)
            throw new DomainException($"Le nom d'utilisateur « {requete.NomUtilisateur} » est déjà pris.");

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
}
