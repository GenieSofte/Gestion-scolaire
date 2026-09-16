using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Interfaces;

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
public sealed class ServiceAuthLocale : IServiceAuthentification
{
    private const int SeuilTentatives = 5;
    private static readonly TimeSpan DureeVerrouillage = TimeSpan.FromMinutes(15);

    // Pleinement qualifié : ce fichier vit dans GenieSoft.Client.Services, où
    // IUtilisateurRepository.cs déclare déjà un type homonyme sans rapport
    // (abstraction HTTP pour ServiceUtilisateurs) — un simple "using" ne
    // suffirait pas à lever l'ambiguïté, un membre de l'espace de noms
    // englobant prime toujours sur les imports "using".
    private readonly GenieSoft.Domain.Interfaces.IUtilisateurRepository _utilisateurs;
    private readonly IUtilisateurRoleRepository _utilisateurRoles;
    private readonly IPermissionRepository _permissions;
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
            new LocalPasswordHasher(),
            new LocalDateTimeProvider(),
            new LocalUnitOfWork(contexte))
    {
    }

    public ServiceAuthLocale(
        GenieSoft.Domain.Interfaces.IUtilisateurRepository utilisateurs,
        IUtilisateurRoleRepository utilisateurRoles,
        IPermissionRepository permissions,
        IPasswordHasher hasher,
        IDateTimeProvider horloge,
        IUnitOfWork uow)
    {
        _utilisateurs = utilisateurs;
        _utilisateurRoles = utilisateurRoles;
        _permissions = permissions;
        _hasher = hasher;
        _horloge = horloge;
        _uow = uow;
    }

    private static GenieSoftLocalDbContext CreerContexteLocal()
    {
        var chemin = Path.Combine(AppContext.BaseDirectory, "geniesoft-local.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        contexte.Database.EnsureCreated();
        return contexte;
    }

    public async Task SeConnecterAsync(string nomUtilisateur, string motDePasse, CancellationToken ct)
    {
        var utilisateur = await _utilisateurs.ObtenirParNomUtilisateurAsync(nomUtilisateur, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new ConnexionEchoueeException("Identifiants invalides.");

        var maintenant = _horloge.Maintenant;

        if (utilisateur.EstVerrouille(maintenant))
        {
            throw new ConnexionEchoueeException("Compte temporairement verrouillé après plusieurs échecs de connexion.");
        }

        if (!utilisateur.Actif)
        {
            throw new ConnexionEchoueeException("Ce compte a été désactivé.");
        }

        if (!_hasher.Verifier(motDePasse, utilisateur.MotDePasseHash))
        {
            utilisateur.EnregistrerEchecConnexion(maintenant, SeuilTentatives, DureeVerrouillage);
            await _uow.EnregistrerAsync(ct);
            throw new ConnexionEchoueeException("Identifiants invalides.");
        }

        utilisateur.EnregistrerConnexionReussie(maintenant);
        await _uow.EnregistrerAsync(ct);

        var rolesUtilisateur = await _utilisateurRoles.ObtenirParUtilisateurAsync(utilisateur.Id, ct);
        var roleIds = rolesUtilisateur.Select(r => r.RoleId).Distinct().ToList();
        var permissions = await _permissions.ObtenirParRolesAsync(roleIds, ct);
        var codes = permissions.Select(p => p.Code).Distinct().ToList();

        SessionUtilisateur.Ouvrir(jeton: null, utilisateur.Id, utilisateur.NomComplet, codes);
    }
}
