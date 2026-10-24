using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Entities;
using GenieSoft.Persistence.Commun.Configurations;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

[Collection("État applicatif statique séquentiel")]
public class ServiceAuthLocaleTests
{
    private static (GenieSoftLocalDbContext Contexte, string Chemin) CreerContexte()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-authlocale-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        contexte.Database.EnsureCreated();
        return (contexte, chemin);
    }

    private static ServiceAuthLocale CreerService(GenieSoftLocalDbContext contexte) => new(
        new LocalUtilisateurRepository(contexte),
        new LocalUtilisateurRoleRepository(contexte),
        new LocalPermissionRepository(contexte),
        new LocalRoleRepository(contexte),
        new LocalPasswordHasher(),
        new LocalDateTimeProvider(),
        new LocalUnitOfWork(contexte));

    private static async Task<(Utilisateur Utilisateur, Guid EtablissementId)> CreerUtilisateurAvecRoleAdministrateurAsync(
        GenieSoftLocalDbContext contexte, string motDePasse, bool actif = true)
    {
        var etablissementId = Guid.NewGuid();
        var hasher = new LocalPasswordHasher();
        var utilisateur = new Utilisateur(etablissementId, "test.local", hasher.Hacher(motDePasse), "Test Local");
        if (!actif)
        {
            utilisateur.Desactiver(DateTime.UtcNow);
        }

        contexte.Utilisateurs.Add(utilisateur);
        contexte.UtilisateurRoles.Add(new UtilisateurRole(etablissementId, utilisateur.Id, RoleConfiguration.IdRoleAdministrateur, rolePrincipal: true, attribuePar: null));
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

        return (utilisateur, etablissementId);
    }

    [Fact]
    public async Task SeConnecterAsync_ouvre_la_session_sans_jeton_avec_les_permissions_du_role()
    {
        var (contexte, chemin) = CreerContexte();
        try
        {
            var (utilisateur, etablissementId) = await CreerUtilisateurAvecRoleAdministrateurAsync(contexte, "MotDePasseSolide123!");
            ConfigurationClientDeTest.DefinirEtablissement(etablissementId);
            SessionUtilisateur.Fermer();

            await CreerService(contexte).SeConnecterAsync("test.local", "MotDePasseSolide123!", TestContext.Current.CancellationToken);

            Assert.True(SessionUtilisateur.EstConnecte);
            Assert.Null(SessionUtilisateur.Jeton);
            Assert.Equal(utilisateur.Id, SessionUtilisateur.UtilisateurId);
            Assert.NotEmpty(SessionUtilisateur.Permissions);
            Assert.Equal("Administrateur", SessionUtilisateur.RoleAffiche);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task SeConnecterAsync_reflete_DoitChangerMotDePasse_de_lentite_locale()
    {
        var (contexte, chemin) = CreerContexte();
        try
        {
            var (utilisateur, etablissementId) = await CreerUtilisateurAvecRoleAdministrateurAsync(contexte, "MotDePasseSolide123!");
            utilisateur.ReinitialiserMotDePasse(new LocalPasswordHasher().Hacher("MotDePasseSolide123!"), DateTime.UtcNow);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
            ConfigurationClientDeTest.DefinirEtablissement(etablissementId);
            SessionUtilisateur.Fermer();

            await CreerService(contexte).SeConnecterAsync("test.local", "MotDePasseSolide123!", TestContext.Current.CancellationToken);

            Assert.True(SessionUtilisateur.DoitChangerMotDePasse);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task SeConnecterAsync_leve_une_exception_pour_un_mauvais_mot_de_passe()
    {
        var (contexte, chemin) = CreerContexte();
        try
        {
            var (_, etablissementId) = await CreerUtilisateurAvecRoleAdministrateurAsync(contexte, "MotDePasseSolide123!");
            ConfigurationClientDeTest.DefinirEtablissement(etablissementId);

            await Assert.ThrowsAsync<ConnexionEchoueeException>(() =>
                CreerService(contexte).SeConnecterAsync("test.local", "MauvaisMotDePasse", TestContext.Current.CancellationToken));
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    /// <summary>Poste neuf ou base effacée : aucun compte n'est encore arrivé. Le dire, au lieu de « mot de passe incorrect » (signalé le 2026-10-24).</summary>
    [Fact]
    public async Task SeConnecterAsync_sur_un_poste_jamais_synchronise_dit_que_la_premiere_connexion_doit_se_faire_en_ligne()
    {
        var (contexte, chemin) = CreerContexte();
        try
        {
            ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());

            var exception = await Assert.ThrowsAsync<ConnexionEchoueeException>(() =>
                CreerService(contexte).SeConnecterAsync("admin", "MotDePasseSolide123!", TestContext.Current.CancellationToken));

            Assert.Equal(ServiceAuthLocale.MessagePosteJamaisSynchronise, exception.Message);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task SeConnecterAsync_leve_une_exception_pour_un_compte_verrouille()
    {
        var (contexte, chemin) = CreerContexte();
        try
        {
            var (_, etablissementId) = await CreerUtilisateurAvecRoleAdministrateurAsync(contexte, "MotDePasseSolide123!");
            ConfigurationClientDeTest.DefinirEtablissement(etablissementId);
            var service = CreerService(contexte);

            for (var i = 0; i < 5; i++)
            {
                await Assert.ThrowsAsync<ConnexionEchoueeException>(() =>
                    service.SeConnecterAsync("test.local", "MauvaisMotDePasse", TestContext.Current.CancellationToken));
            }

            // Même avec le BON mot de passe, la réponse est celle d'un mauvais mot de passe (pas d'oracle pendant le verrouillage) ;
            // le message unique mentionne le blocage pour que l'utilisateur légitime comprenne.
            var exception = await Assert.ThrowsAsync<ConnexionEchoueeException>(() =>
                service.SeConnecterAsync("test.local", "MotDePasseSolide123!", TestContext.Current.CancellationToken));
            Assert.Equal(GenieSoft.Domain.Regles.PolitiqueConnexion.MessageIdentifiantsInvalides, exception.Message);
            Assert.Contains("bloqué", exception.Message);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task SeConnecterAsync_leve_une_exception_pour_un_compte_desactive()
    {
        var (contexte, chemin) = CreerContexte();
        try
        {
            var (_, etablissementId) = await CreerUtilisateurAvecRoleAdministrateurAsync(contexte, "MotDePasseSolide123!", actif: false);
            ConfigurationClientDeTest.DefinirEtablissement(etablissementId);

            var exception = await Assert.ThrowsAsync<ConnexionEchoueeException>(() =>
                CreerService(contexte).SeConnecterAsync("test.local", "MotDePasseSolide123!", TestContext.Current.CancellationToken));
            Assert.Contains("désactivé", exception.Message);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task SeConnecterAsync_un_compte_desactive_avec_un_mauvais_mot_de_passe_ne_revele_pas_la_desactivation()
    {
        var (contexte, chemin) = CreerContexte();
        try
        {
            var (_, etablissementId) = await CreerUtilisateurAvecRoleAdministrateurAsync(contexte, "MotDePasseSolide123!", actif: false);
            ConfigurationClientDeTest.DefinirEtablissement(etablissementId);

            var exception = await Assert.ThrowsAsync<ConnexionEchoueeException>(() =>
                CreerService(contexte).SeConnecterAsync("test.local", "MauvaisMotDePasse", TestContext.Current.CancellationToken));
            Assert.Equal(GenieSoft.Domain.Regles.PolitiqueConnexion.MessageIdentifiantsInvalides, exception.Message);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task RestaurerAsync_ouvre_la_session_pour_un_compte_valide()
    {
        var (contexte, chemin) = CreerContexte();
        try
        {
            var (utilisateur, etablissementId) = await CreerUtilisateurAvecRoleAdministrateurAsync(contexte, "MotDePasseSolide123!");
            ConfigurationClientDeTest.DefinirEtablissement(etablissementId);
            SessionUtilisateur.Fermer();

            var resultat = await CreerService(contexte).RestaurerAsync(utilisateur.Id, TestContext.Current.CancellationToken);

            Assert.Equal(ResultatRestaurationSession.SessionRestauree, resultat);
            Assert.True(SessionUtilisateur.EstConnecte);
            Assert.Equal(utilisateur.Id, SessionUtilisateur.UtilisateurId);
            Assert.NotEmpty(SessionUtilisateur.Permissions);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task RestaurerAsync_refuse_un_compte_desactive_sans_ouvrir_de_session()
    {
        var (contexte, chemin) = CreerContexte();
        try
        {
            var (utilisateur, etablissementId) = await CreerUtilisateurAvecRoleAdministrateurAsync(contexte, "MotDePasseSolide123!", actif: false);
            ConfigurationClientDeTest.DefinirEtablissement(etablissementId);
            SessionUtilisateur.Fermer();

            var resultat = await CreerService(contexte).RestaurerAsync(utilisateur.Id, TestContext.Current.CancellationToken);

            Assert.Equal(ResultatRestaurationSession.CompteDesactive, resultat);
            Assert.False(SessionUtilisateur.EstConnecte);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task RestaurerAsync_refuse_un_utilisateur_introuvable()
    {
        var (contexte, chemin) = CreerContexte();
        try
        {
            ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
            SessionUtilisateur.Fermer();

            var resultat = await CreerService(contexte).RestaurerAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);

            Assert.Equal(ResultatRestaurationSession.SessionInvalide, resultat);
            Assert.False(SessionUtilisateur.EstConnecte);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task RestaurerAsync_refuse_un_compte_qui_doit_encore_changer_son_mot_de_passe()
    {
        var (contexte, chemin) = CreerContexte();
        try
        {
            var (utilisateur, etablissementId) = await CreerUtilisateurAvecRoleAdministrateurAsync(contexte, "MotDePasseSolide123!");
            utilisateur.ReinitialiserMotDePasse(new LocalPasswordHasher().Hacher("MotDePasseSolide123!"), DateTime.UtcNow);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
            ConfigurationClientDeTest.DefinirEtablissement(etablissementId);
            SessionUtilisateur.Fermer();

            var resultat = await CreerService(contexte).RestaurerAsync(utilisateur.Id, TestContext.Current.CancellationToken);

            Assert.Equal(ResultatRestaurationSession.SessionInvalide, resultat);
            Assert.False(SessionUtilisateur.EstConnecte);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
