using System;
using System.Threading;
using System.Threading.Tasks;

namespace GenieSoft.Client.Services;

/// <summary>Ce que l'onglet « Compte et sécurité » affiche du compte connecté (RAPPORT.md §102, lot 1A) : un onglet « Compte » qui n'affichait rien du compte.</summary>
/// <param name="NomUtilisateur">L'identifiant de connexion (jamais le mot de passe ni son hash).</param>
/// <param name="RoleNom">Le rôle principal, ou null s'il n'en a aucun.</param>
/// <param name="EtablissementNom">Le nom de l'établissement, ou null s'il n'est pas encore descendu par synchronisation.</param>
/// <param name="DerniereConnexion">La dernière connexion enregistrée (UTC), ou null si aucune.</param>
public sealed record ProfilCompte(Guid Id, string NomComplet, string NomUtilisateur, string? RoleNom, string? EtablissementNom, DateTime? DerniereConnexion);

/// <summary>Lecture du compte de l'utilisateur connecté sur ce poste. Lecture seule, 100 % locale (hors ligne).</summary>
public interface IServiceMonCompte
{
    /// <summary>Le profil de l'utilisateur connecté, ou null si personne n'est connecté ou si son compte est absent de la base locale (pas encore synchronisé).</summary>
    Task<ProfilCompte?> ObtenirAsync(CancellationToken ct);
}
