using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Interfaces;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale de <see cref="IServiceReverificationMotDePasse"/>.
///
/// Pourquoi le compteur d'échecs du COMPTE (<c>Utilisateur.TentativesEchec</c>, persisté en SQLite) plutôt
/// qu'un compteur en mémoire : un compteur en mémoire repart à zéro à chaque redémarrage de l'application, et
/// « Rester connecté » restaure la session sans mot de passe — quelqu'un devant un poste d'administrateur
/// resté ouvert aurait pu relancer l'appli pour obtenir de nouveaux essais à l'infini. Ici, trop d'échecs
/// verrouillent le compte pour <see cref="PolitiqueVerrouillageCompte.DureeVerrouillage"/>, comme à la connexion
/// (mêmes seuils, même compteur) : redémarrer ne change rien.
///
/// Chaque appel ouvre son propre contexte (un contexte par opération, comme le reste du client) : ce service
/// est enregistré en Singleton sans état.</summary>
public sealed class ServiceReverificationMotDePasse : IServiceReverificationMotDePasse
{
    private readonly Func<GenieSoftLocalDbContext> _ouvrirContexte;
    private readonly IPasswordHasher _hasher;
    private readonly IDateTimeProvider _horloge;

    /// <param name="ouvrirContexte">Substituable par les tests (base SQLite jetable) ; défaut : la vraie base du poste.</param>
    public ServiceReverificationMotDePasse(
        Func<GenieSoftLocalDbContext>? ouvrirContexte = null, IPasswordHasher? hasher = null, IDateTimeProvider? horloge = null)
    {
        _ouvrirContexte = ouvrirContexte ?? GenieSoftLocalDbContext.OuvrirBaseParDefaut;
        _hasher = hasher ?? new LocalPasswordHasher();
        _horloge = horloge ?? new LocalDateTimeProvider();
    }

    public async Task<ResultatReverification> VerifierAsync(string motDePasse, CancellationToken ct)
    {
        if (SessionUtilisateur.UtilisateurId is not { } utilisateurId)
        {
            return new ResultatReverification(StatutReverification.Indisponible);
        }

        await using var contexte = _ouvrirContexte();
        var utilisateurs = new LocalUtilisateurRepository(contexte);
        var utilisateur = await utilisateurs.ObtenirParIdAsync(utilisateurId, ConfigurationClient.Actuelle.EtablissementId, ct);
        if (utilisateur is null || !utilisateur.Actif)
        {
            return new ResultatReverification(StatutReverification.Indisponible);
        }

        var maintenant = _horloge.Maintenant;
        if (utilisateur.EstVerrouille(maintenant))
        {
            return new ResultatReverification(StatutReverification.CompteVerrouille, 0, utilisateur.VerrouilleJusquA);
        }

        if (string.IsNullOrEmpty(motDePasse) || !_hasher.Verifier(motDePasse, utilisateur.MotDePasseHash))
        {
            utilisateur.EnregistrerEchecConnexion(maintenant, PolitiqueVerrouillageCompte.SeuilTentatives, PolitiqueVerrouillageCompte.DureeVerrouillage);
            await contexte.SaveChangesAsync(ct);

            return utilisateur.EstVerrouille(maintenant)
                ? new ResultatReverification(StatutReverification.CompteVerrouille, 0, utilisateur.VerrouilleJusquA)
                : new ResultatReverification(StatutReverification.MotDePasseIncorrect,
                    Math.Max(0, PolitiqueVerrouillageCompte.SeuilTentatives - utilisateur.TentativesEchec));
        }

        // Un mot de passe correct remet le compteur à zéro (une faute de frappe d'hier ne doit pas compter
        // contre l'utilisateur) — seulement s'il y avait des échecs, pour ne pas réécrire (et synchroniser)
        // l'utilisateur à chaque confirmation réussie.
        if (utilisateur.TentativesEchec > 0)
        {
            utilisateur.EnregistrerConnexionReussie(maintenant);
            await contexte.SaveChangesAsync(ct);
        }

        return new ResultatReverification(StatutReverification.Valide);
    }
}
