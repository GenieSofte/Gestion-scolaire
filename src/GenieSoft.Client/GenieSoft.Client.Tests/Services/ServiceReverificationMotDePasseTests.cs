using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Couvre la ré-authentification par mot de passe avant une décision définitive (RAPPORT.md §93) : vérification
/// contre la copie locale du hash, compteur d'échecs PERSISTANT du compte, verrouillage, et cas « impossible de vérifier ».</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceReverificationMotDePasseTests
{
    private sealed class HorlogeFixe : IDateTimeProvider
    {
        public DateTime Maintenant { get; set; } = new(2026, 10, 14, 10, 0, 0, DateTimeKind.Utc);
    }

    private sealed record Banc(string Chemin, Guid EtablissementId, Utilisateur Utilisateur, HorlogeFixe Horloge)
    {
        public GenieSoftLocalDbContext Ouvrir() => new(GenieSoftLocalDbContext.CreerOptions(Chemin));

        public ServiceReverificationMotDePasse CreerService() => new(Ouvrir, new LocalPasswordHasher(), Horloge);

        public async Task<Utilisateur> RelireUtilisateurAsync()
        {
            await using var contexte = Ouvrir();
            return await contexte.Utilisateurs.AsNoTracking().SingleAsync(u => u.Id == Utilisateur.Id, TestContext.Current.CancellationToken);
        }
    }

    private const string BonMotDePasse = "MotDePasseSolide123!";

    private static async Task<Banc> CreerBancAsync(bool ouvrirSession = true, bool actif = true, bool persister = true)
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-reverif-{Guid.NewGuid()}.db");
        var etablissementId = Guid.NewGuid();
        ConfigurationClientDeTest.DefinirEtablissement(etablissementId);

        var utilisateur = new Utilisateur(etablissementId, "admin.local", new LocalPasswordHasher().Hacher(BonMotDePasse), "Admin Local");
        if (!actif) utilisateur.Desactiver(DateTime.UtcNow);

        await using (var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin)))
        {
            contexte.Database.EnsureCreated();
            if (persister)
            {
                contexte.Utilisateurs.Add(utilisateur);
                await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
            }
        }

        SessionUtilisateur.Fermer();
        if (ouvrirSession) SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Admin Local", []);

        return new Banc(chemin, etablissementId, utilisateur, new HorlogeFixe());
    }

    [Fact]
    public async Task Le_bon_mot_de_passe_est_valide()
    {
        var banc = await CreerBancAsync();
        try
        {
            var resultat = await banc.CreerService().VerifierAsync(BonMotDePasse, TestContext.Current.CancellationToken);

            Assert.Equal(StatutReverification.Valide, resultat.Statut);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Un_mauvais_mot_de_passe_est_refuse_et_les_essais_restants_diminuent()
    {
        var banc = await CreerBancAsync();
        try
        {
            var service = banc.CreerService();

            var premier = await service.VerifierAsync("mauvais", TestContext.Current.CancellationToken);
            var second = await service.VerifierAsync("encore-mauvais", TestContext.Current.CancellationToken);

            Assert.Equal(StatutReverification.MotDePasseIncorrect, premier.Statut);
            Assert.Equal(4, premier.EssaisRestants);
            Assert.Equal(3, second.EssaisRestants);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Un_mot_de_passe_vide_est_refuse_comme_un_essai_rate()
    {
        var banc = await CreerBancAsync();
        try
        {
            var resultat = await banc.CreerService().VerifierAsync(string.Empty, TestContext.Current.CancellationToken);

            Assert.Equal(StatutReverification.MotDePasseIncorrect, resultat.Statut);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Le_compteur_d_echecs_est_conserve_en_base_et_donc_insensible_a_un_redemarrage_de_l_application()
    {
        var banc = await CreerBancAsync();
        try
        {
            await banc.CreerService().VerifierAsync("mauvais", TestContext.Current.CancellationToken);
            await banc.CreerService().VerifierAsync("mauvais", TestContext.Current.CancellationToken);

            // Un « redémarrage » : un service tout neuf sur la même base reprend là où le compteur s'est arrêté.
            var apresRedemarrage = await banc.CreerService().VerifierAsync("mauvais", TestContext.Current.CancellationToken);

            Assert.Equal(2, apresRedemarrage.EssaisRestants);
            Assert.Equal(3, (await banc.RelireUtilisateurAsync()).TentativesEchec);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Cinq_echecs_verrouillent_le_compte_meme_si_le_bon_mot_de_passe_est_ensuite_saisi()
    {
        var banc = await CreerBancAsync();
        try
        {
            var service = banc.CreerService();
            ResultatReverification dernier = null!;
            for (var i = 0; i < PolitiqueVerrouillageCompte.SeuilTentatives; i++)
            {
                dernier = await service.VerifierAsync("mauvais", TestContext.Current.CancellationToken);
            }

            Assert.Equal(StatutReverification.CompteVerrouille, dernier.Statut);
            Assert.Equal(banc.Horloge.Maintenant + PolitiqueVerrouillageCompte.DureeVerrouillage, dernier.VerrouilleJusquA);

            var avecLeBonMotDePasse = await service.VerifierAsync(BonMotDePasse, TestContext.Current.CancellationToken);
            Assert.Equal(StatutReverification.CompteVerrouille, avecLeBonMotDePasse.Statut);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Le_verrouillage_prend_fin_apres_sa_duree()
    {
        var banc = await CreerBancAsync();
        try
        {
            var service = banc.CreerService();
            for (var i = 0; i < PolitiqueVerrouillageCompte.SeuilTentatives; i++)
            {
                await service.VerifierAsync("mauvais", TestContext.Current.CancellationToken);
            }

            banc.Horloge.Maintenant += PolitiqueVerrouillageCompte.DureeVerrouillage + TimeSpan.FromSeconds(1);
            var resultat = await service.VerifierAsync(BonMotDePasse, TestContext.Current.CancellationToken);

            Assert.Equal(StatutReverification.Valide, resultat.Statut);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Un_mot_de_passe_correct_remet_le_compteur_a_zero()
    {
        var banc = await CreerBancAsync();
        try
        {
            var service = banc.CreerService();
            await service.VerifierAsync("mauvais", TestContext.Current.CancellationToken);
            await service.VerifierAsync("mauvais", TestContext.Current.CancellationToken);
            Assert.Equal(2, (await banc.RelireUtilisateurAsync()).TentativesEchec);

            await service.VerifierAsync(BonMotDePasse, TestContext.Current.CancellationToken);

            Assert.Equal(0, (await banc.RelireUtilisateurAsync()).TentativesEchec);
            var suivant = await service.VerifierAsync("mauvais", TestContext.Current.CancellationToken);
            Assert.Equal(4, suivant.EssaisRestants);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Une_confirmation_reussie_sans_echec_prealable_n_ecrit_rien_en_base()
    {
        var banc = await CreerBancAsync();
        try
        {
            var avant = await banc.RelireUtilisateurAsync();

            await banc.CreerService().VerifierAsync(BonMotDePasse, TestContext.Current.CancellationToken);

            var apres = await banc.RelireUtilisateurAsync();
            Assert.Equal(avant.Version, apres.Version);
            Assert.Equal(avant.DerniereConnexion, apres.DerniereConnexion);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Sans_session_ouverte_la_verification_est_impossible()
    {
        var banc = await CreerBancAsync(ouvrirSession: false);

        var resultat = await banc.CreerService().VerifierAsync(BonMotDePasse, TestContext.Current.CancellationToken);

        Assert.Equal(StatutReverification.Indisponible, resultat.Statut);
    }

    [Fact]
    public async Task Un_utilisateur_absent_de_la_base_locale_rend_la_verification_impossible_sans_compter_d_essai()
    {
        var banc = await CreerBancAsync(persister: false);
        try
        {
            var resultat = await banc.CreerService().VerifierAsync(BonMotDePasse, TestContext.Current.CancellationToken);

            Assert.Equal(StatutReverification.Indisponible, resultat.Statut);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Un_compte_desactive_ne_peut_pas_confirmer()
    {
        var banc = await CreerBancAsync(actif: false);
        try
        {
            var resultat = await banc.CreerService().VerifierAsync(BonMotDePasse, TestContext.Current.CancellationToken);

            Assert.Equal(StatutReverification.Indisponible, resultat.Statut);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task La_politique_est_la_meme_que_celle_annoncee_a_la_connexion()
    {
        // « Après 5 tentatives, l'accès est bloqué 15 minutes » (ConnexionViewModel.MessageErreurParDefaut).
        Assert.Equal(5, PolitiqueVerrouillageCompte.SeuilTentatives);
        Assert.Equal(TimeSpan.FromMinutes(15), PolitiqueVerrouillageCompte.DureeVerrouillage);
        await Task.CompletedTask;
    }
}
