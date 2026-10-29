using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.Services;

/// <summary>
/// Authentifie contre la base locale SQLite (GenieSoftLocalDbContext) au
/// lieu de l'Api — reproduit l'algorithme d'AuthentifierUtilisateurHandler
/// (GenieSoft.Application) à l'identique, à ceci près : aucun jeton JWT
/// n'est généré (SessionUtilisateur.Jeton reste null pour une session
/// locale — voir SessionUtilisateur.EstConnecte), et les échecs sont
/// signalés par ConnexionEchoueeException plutôt que par les exceptions
/// d'GenieSoft.Application (ce service ne référence pas cette couche).
/// </summary>
public sealed class ServiceAuthLocale : IServiceAuthentification, IServiceRestaurationSessionLocale
{
    public const string MessagePosteJamaisSynchronise =
        "Ce poste ne connaît encore aucun compte : il n'a jamais été synchronisé. La première connexion doit se faire en ligne.";

    private const int SeuilTentatives = PolitiqueVerrouillageCompte.SeuilTentatives;
    private static readonly TimeSpan DureeVerrouillage = PolitiqueVerrouillageCompte.DureeVerrouillage;

    // Pleinement qualifié : ce fichier vit dans GenieSoft.Client.Services, où
    // IUtilisateurRepository.cs déclare déjà un type homonyme sans rapport
    // (abstraction HTTP pour ServiceUtilisateurs) — un simple "using" ne
    // suffirait pas à lever l'ambiguïté, un membre de l'espace de noms
    // englobant prime toujours sur les imports "using".
    private readonly GenieSoft.Domain.Interfaces.IUtilisateurRepository _utilisateurs;
    private readonly IUtilisateurRoleRepository _utilisateurRoles;
    private readonly IPermissionRepository _permissions;

    // Pleinement qualifié : même raison que IUtilisateurRepository ci-dessus,
    // GenieSoft.Client.Services déclare aussi un IRoleRepository homonyme
    // sans rapport (abstraction HTTP).
    private readonly GenieSoft.Domain.Interfaces.IRoleRepository _roles;
    private readonly IPasswordHasher _hasher;
    private readonly IDateTimeProvider _horloge;
    private readonly IUnitOfWork _uow;

    public ServiceAuthLocale() : this(CreerContexteLocal())
    {
    }

    private ServiceAuthLocale(GenieSoftLocalDbContext contexte)
        : this(
            new LocalUtilisateurRepository(contexte),
            new LocalUtilisateurRoleRepository(contexte),
            new LocalPermissionRepository(contexte),
            new LocalRoleRepository(contexte),
            new LocalPasswordHasher(),
            new LocalDateTimeProvider(),
            new LocalUnitOfWork(contexte))
    {
    }

    public ServiceAuthLocale(
        GenieSoft.Domain.Interfaces.IUtilisateurRepository utilisateurs,
        IUtilisateurRoleRepository utilisateurRoles,
        IPermissionRepository permissions,
        GenieSoft.Domain.Interfaces.IRoleRepository roles,
        IPasswordHasher hasher,
        IDateTimeProvider horloge,
        IUnitOfWork uow)
    {
        _utilisateurs = utilisateurs;
        _utilisateurRoles = utilisateurRoles;
        _permissions = permissions;
        _roles = roles;
        _hasher = hasher;
        _horloge = horloge;
        _uow = uow;
    }

    private static GenieSoftLocalDbContext CreerContexteLocal() => GenieSoftLocalDbContext.OuvrirBaseParDefaut();

    public async Task SeConnecterAsync(string nomUtilisateur, string motDePasse, CancellationToken ct)
    {
        // Même ordre et même réponse que le serveur (AuthentifierUtilisateurHandler) : inconnu, verrouillé et mauvais mot de passe
        // sont indiscernables ; « désactivé » n'est dit qu'au détenteur du bon mot de passe.
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var utilisateur = await _utilisateurs.ObtenirParNomUtilisateurAsync(nomUtilisateur, etablissementId, ct);
        if (utilisateur is null)
        {
            // Poste neuf (ou base effacée) : AUCUN compte n'est encore arrivé par la synchronisation. Ce n'est pas un mauvais mot de
            // passe, et le dire ainsi égarait l'utilisateur (signalé le 2026-10-24). Rien à cacher : le poste ne connaît personne.
            if ((await _utilisateurs.ObtenirTousAsync(etablissementId, ct)).Count == 0)
            {
                throw new ConnexionEchoueeException(MessagePosteJamaisSynchronise);
            }

            _ = _hasher.Hacher(motDePasse);
            throw new ConnexionEchoueeException(PolitiqueConnexion.MessageIdentifiantsInvalides);
        }

        var maintenant = _horloge.Maintenant;

        if (utilisateur.EstVerrouille(maintenant))
        {
            throw new ConnexionEchoueeException(PolitiqueConnexion.MessageIdentifiantsInvalides);
        }

        if (!_hasher.Verifier(motDePasse, utilisateur.MotDePasseHash))
        {
            utilisateur.EnregistrerEchecConnexion(maintenant, SeuilTentatives, DureeVerrouillage);
            await _uow.EnregistrerAsync(ct);
            throw new ConnexionEchoueeException(PolitiqueConnexion.MessageIdentifiantsInvalides);
        }

        if (!utilisateur.Actif)
        {
            throw new ConnexionEchoueeException("Ce compte a été désactivé.");
        }

        if (utilisateur.MotDePasseTemporaireExpire(maintenant))
        {
            throw new ConnexionEchoueeException(PolitiqueConnexion.MessageMotDePasseTemporaireExpire);
        }

        utilisateur.EnregistrerConnexionReussie(maintenant);
        await _uow.EnregistrerAsync(ct);

        await OuvrirSessionAsync(utilisateur, ct);
    }

    /// <summary>Restaure une session persistée par ServiceSessionPersistante ("Rester
    /// connecté sur ce poste") : revalide le compte en base locale (actif, non verrouillé,
    /// mot de passe pas en attente de changement) avant d'ouvrir la session — ne fait
    /// jamais confiance au seul fait qu'un identifiant utilisateur a été persisté.</summary>
    public async Task<ResultatRestaurationSession> RestaurerAsync(Guid utilisateurId, CancellationToken ct)
    {
        var utilisateur = await _utilisateurs.ObtenirParIdAsync(utilisateurId, ConfigurationClient.Actuelle.EtablissementId, ct);
        if (utilisateur is null || utilisateur.EstVerrouille(_horloge.Maintenant) || utilisateur.DoitChangerMotDePasse)
        {
            return ResultatRestaurationSession.SessionInvalide;
        }

        if (!utilisateur.Actif)
        {
            return ResultatRestaurationSession.CompteDesactive;
        }

        await OuvrirSessionAsync(utilisateur, ct);
        return ResultatRestaurationSession.SessionRestauree;
    }

    private async Task OuvrirSessionAsync(Utilisateur utilisateur, CancellationToken ct)
    {
        var rolesUtilisateur = await _utilisateurRoles.ObtenirParUtilisateurAsync(utilisateur.Id, ct);
        var roleIds = rolesUtilisateur.Select(r => r.RoleId).Distinct().ToList();
        var permissions = await _permissions.ObtenirParRolesAsync(roleIds, ct);
        // Rôle Enseignant (RAPPORT.md §143) : mêmes permissions effectives que le jeton du serveur, et même périmètre.
        var estEnseignant = false;
        foreach (var roleId in roleIds)
            if ((await _roles.ObtenirParIdAsync(roleId, ct))?.Code == GenieSoft.Domain.Regles.PerimetreEnseignant.CodeRole) estEnseignant = true;
        var codes = GenieSoft.Domain.Regles.PerimetreEnseignant.PermissionsEffectives(permissions.Select(p => p.Code).Distinct(), estEnseignant);

        // Même motif que AuthentifierUtilisateurHandler (GenieSoft.Application) :
        // le rôle marqué RolePrincipal s'il y en a un, sinon le premier attribué.
        var rolePrincipal = rolesUtilisateur.FirstOrDefault(r => r.RolePrincipal) ?? rolesUtilisateur.FirstOrDefault();
        var roleNom = rolePrincipal is not null ? (await _roles.ObtenirParIdAsync(rolePrincipal.RoleId, ct))?.Nom : null;

        SessionUtilisateur.Ouvrir(jeton: null, utilisateur.Id, utilisateur.NomComplet, codes, utilisateur.DoitChangerMotDePasse, roleNom,
            utilisateur.ReinitialiseParSupportLe, estEnseignant);
    }
}
