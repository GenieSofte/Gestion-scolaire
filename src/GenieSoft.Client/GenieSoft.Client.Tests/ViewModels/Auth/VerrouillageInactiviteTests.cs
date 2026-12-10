using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels;
using GenieSoft.Client.ViewModels.Auth;
using GenieSoft.Client.Views;
using Xunit;

namespace GenieSoft.Client.Tests.ViewModels.Auth;

/// <summary>AUDIT S-2 : signalé le 2026-10-31, un compte comptable restait ouvert plus de 4 heures sur un poste sans surveillance.</summary>
[Collection("État applicatif statique séquentiel")]
public class VerrouillageInactiviteTests : IDisposable
{
    private static readonly Guid Compte = Guid.NewGuid();
    private DateTime _maintenant = new(2026, 10, 31, 8, 0, 0, DateTimeKind.Utc);

    public void Dispose() => SessionUtilisateur.Fermer();

    private sealed class ReverificationFactice(ResultatReverification resultat) : IServiceReverificationMotDePasse
    {
        public string? MotDePasseRecu { get; private set; }

        public Task<ResultatReverification> VerifierAsync(string motDePasse, CancellationToken ct)
        {
            MotDePasseRecu = motDePasse;
            return Task.FromResult(resultat);
        }
    }

    private sealed class SessionPersistanteFactice : IServiceSessionPersistante
    {
        public Guid? Enregistre { get; set; }

        public Task EnregistrerAsync(Guid utilisateurId, CancellationToken ct)
        {
            Enregistre = utilisateurId;
            return Task.CompletedTask;
        }

        public Task<Guid?> LireAsync(CancellationToken ct) => Task.FromResult(Enregistre);

        public void Effacer() => Enregistre = null;
    }

    private MainViewModel Principal(ResultatReverification? resultat = null, SessionPersistanteFactice? persistance = null)
    {
        SessionUtilisateur.Ouvrir("jeton-test", Compte, "Awa Test", []);
        return new MainViewModel
        {
            Inactivite = new SurveillanceInactivite(SurveillanceInactivite.DelaiParDefaut, () => _maintenant),
            Reverification = new ReverificationFactice(resultat ?? new ResultatReverification(StatutReverification.Valide)),
            SessionPersistante = persistance ?? new SessionPersistanteFactice(),
        };
    }

    [Fact]
    public void La_surveillance_n_expire_qu_au_bout_du_delai_sans_activite()
    {
        var surveillance = new SurveillanceInactivite(TimeSpan.FromMinutes(15), () => _maintenant);

        _maintenant = _maintenant.AddMinutes(14);
        Assert.False(surveillance.EstExpiree);

        surveillance.Signaler();
        _maintenant = _maintenant.AddMinutes(14);
        Assert.False(surveillance.EstExpiree);

        _maintenant = _maintenant.AddMinutes(1);
        Assert.True(surveillance.EstExpiree);
    }

    [AvaloniaFact]
    public void Deux_heures_sans_activite_verrouillent_la_session_sans_la_fermer()
    {
        var principal = Principal();

        _maintenant = _maintenant.Add(SurveillanceInactivite.DelaiParDefaut);
        principal.VerifierInactivite();

        Assert.NotNull(principal.Verrouillage);
        Assert.True(SessionUtilisateur.EstConnecte);
    }

    /// <summary>Au réveil du poste, le premier mouvement de souris précède le contrôle périodique : il ne doit pas effacer l'inactivité.</summary>
    [AvaloniaFact]
    public void Un_geste_apres_le_delai_verrouille_au_lieu_de_repousser()
    {
        var principal = Principal();

        _maintenant = _maintenant.AddHours(3);
        principal.SignalerActivite();

        Assert.NotNull(principal.Verrouillage);
    }

    [AvaloniaFact]
    public void Sans_session_ouverte_rien_ne_se_verrouille()
    {
        var principal = Principal();
        SessionUtilisateur.Fermer();

        _maintenant = _maintenant.AddHours(2);
        principal.VerifierInactivite();
        Assert.Null(principal.Verrouillage);

        // Le temps passé sur l'écran de connexion ne compte pas : la personne qui vient de se connecter n'est pas verrouillée aussitôt.
        SessionUtilisateur.Ouvrir("jeton-test", Compte, "Awa Test", []);
        principal.VerifierInactivite();
        Assert.Null(principal.Verrouillage);
    }

    [AvaloniaFact]
    public void Une_saisie_au_clavier_dans_la_fenetre_repousse_le_verrouillage()
    {
        var principal = Principal();
        var vue = new MainView { DataContext = principal };
        var fenetre = new Window { Width = 800, Height = 600, Content = vue };
        fenetre.Show();
        try
        {
            _maintenant = _maintenant.Add(SurveillanceInactivite.DelaiParDefaut - TimeSpan.FromMinutes(1));
            fenetre.KeyPressQwerty(PhysicalKey.A, RawInputModifiers.None);
            _maintenant = _maintenant.Add(SurveillanceInactivite.DelaiParDefaut - TimeSpan.FromMinutes(1));

            principal.VerifierInactivite();

            Assert.Null(principal.Verrouillage);
        }
        finally
        {
            fenetre.Close();
            vue.DataContext = null;   // MainViewModel reste abonné à ServiceModal, global : une vue branchée recevrait les modales d'autres tests
        }
    }

    [AvaloniaFact]
    public void L_ecran_verrouille_cache_le_contenu_de_la_session()
    {
        var principal = Principal();
        var vue = new MainView { DataContext = principal };
        var fenetre = new Window { Width = 800, Height = 600, Content = vue };
        fenetre.Show();
        try
        {
            _maintenant = _maintenant.Add(SurveillanceInactivite.DelaiParDefaut);
            principal.VerifierInactivite();
            fenetre.UpdateLayout();

            var textes = vue.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();
            Assert.Contains("Session verrouillée", textes);
            var contenu = vue.GetVisualDescendants().OfType<ContentControl>().First(c => c.Name == "ContenuSession");
            Assert.False(contenu.IsEffectivelyVisible);
        }
        finally
        {
            fenetre.Close();
            vue.DataContext = null;   // MainViewModel reste abonné à ServiceModal, global : une vue branchée recevrait les modales d'autres tests
        }
    }

    [AvaloniaFact]
    public async Task Le_bon_mot_de_passe_deverrouille_et_repart_pour_deux_heures()
    {
        var principal = Principal();
        _maintenant = _maintenant.Add(SurveillanceInactivite.DelaiParDefaut);
        principal.VerifierInactivite();

        principal.Verrouillage!.MotDePasse = "le-bon";
        await principal.Verrouillage.DeverrouillerCommand.ExecuteAsync(null);

        Assert.Null(principal.Verrouillage);
        principal.VerifierInactivite();
        Assert.Null(principal.Verrouillage);
    }

    [Fact]
    public async Task Un_mauvais_mot_de_passe_laisse_verrouille_et_vide_le_champ()
    {
        var vm = new VerrouillageViewModel(new ReverificationFactice(new ResultatReverification(StatutReverification.MotDePasseIncorrect, 2)), "Awa Test");
        var deverrouille = false;
        vm.Deverrouille += (_, _) => deverrouille = true;

        vm.MotDePasse = "faux";
        await vm.DeverrouillerCommand.ExecuteAsync(null);

        Assert.False(deverrouille);
        Assert.Equal(string.Empty, vm.MotDePasse);
        Assert.Contains("2 essais", vm.Erreur);
    }

    [Fact]
    public async Task L_oeil_affiche_le_mot_de_passe_puis_le_remasque_apres_un_essai()
    {
        var vm = new VerrouillageViewModel(new ReverificationFactice(new ResultatReverification(StatutReverification.MotDePasseIncorrect, 2)), "Awa Test");
        Assert.False(vm.MotDePasseVisible); // masqué à chaque verrouillage

        vm.BasculerVisibiliteMotDePasseCommand.Execute(null);
        Assert.True(vm.MotDePasseVisible);

        vm.MotDePasse = "faux";
        await vm.DeverrouillerCommand.ExecuteAsync(null);
        Assert.False(vm.MotDePasseVisible);
    }

    [Fact]
    public async Task L_oeil_se_remasque_tout_seul_apres_le_delai()
    {
        var vm = new VerrouillageViewModel(new ReverificationFactice(new ResultatReverification(StatutReverification.Valide)), "Awa Test") { DelaiMasquage = TimeSpan.FromMilliseconds(50) };

        vm.BasculerVisibiliteMotDePasseCommand.Execute(null);
        Assert.True(vm.MotDePasseVisible);

        for (var i = 0; i < 100 && vm.MotDePasseVisible; i++) await Task.Delay(20);
        Assert.False(vm.MotDePasseVisible);
    }

    [Fact]
    public async Task Un_compte_verrouille_ou_une_verification_impossible_ne_deverrouillent_pas()
    {
        foreach (var resultat in new[]
                 {
                     new ResultatReverification(StatutReverification.CompteVerrouille, 0, DateTime.UtcNow.AddMinutes(10)),
                     new ResultatReverification(StatutReverification.Indisponible),
                 })
        {
            var vm = new VerrouillageViewModel(new ReverificationFactice(resultat), "Awa Test");
            var deverrouille = false;
            vm.Deverrouille += (_, _) => deverrouille = true;

            vm.MotDePasse = "le-bon";
            await vm.DeverrouillerCommand.ExecuteAsync(null);

            Assert.False(deverrouille);
            Assert.Contains("déconnecter", vm.Erreur);
        }
    }

    [AvaloniaFact]
    public void Se_deconnecter_depuis_l_ecran_verrouille_ferme_la_session()
    {
        var principal = Principal();
        _maintenant = _maintenant.Add(SurveillanceInactivite.DelaiParDefaut);
        principal.VerifierInactivite();

        principal.Verrouillage!.SeDeconnecterCommand.Execute(null);

        Assert.False(SessionUtilisateur.EstConnecte);
        Assert.Null(principal.Verrouillage);
    }

    /// <summary>Sinon, fermer et relancer l'application contourne le verrouillage grâce à « Rester connecté ».</summary>
    [AvaloniaFact]
    public async Task Rester_connecte_est_retire_pendant_le_verrouillage_et_rendu_au_deverrouillage()
    {
        var persistance = new SessionPersistanteFactice { Enregistre = Compte };
        var principal = Principal(persistance: persistance);

        _maintenant = _maintenant.Add(SurveillanceInactivite.DelaiParDefaut);
        principal.VerifierInactivite();
        Assert.Null(persistance.Enregistre);

        principal.Verrouillage!.MotDePasse = "le-bon";
        await principal.Verrouillage.DeverrouillerCommand.ExecuteAsync(null);

        Assert.Equal(Compte, persistance.Enregistre);
    }

    [AvaloniaFact]
    public async Task Sans_rester_connecte_le_deverrouillage_ne_l_active_pas()
    {
        var persistance = new SessionPersistanteFactice();
        var principal = Principal(persistance: persistance);

        _maintenant = _maintenant.Add(SurveillanceInactivite.DelaiParDefaut);
        principal.VerifierInactivite();
        principal.Verrouillage!.MotDePasse = "le-bon";
        await principal.Verrouillage.DeverrouillerCommand.ExecuteAsync(null);

        Assert.Null(persistance.Enregistre);
    }

    [AvaloniaFact]
    public void La_session_porte_son_auteur_sur_les_saisies_du_poste()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Compte, "Awa Test", []);
        Assert.Equal(Compte, GenieSoft.Client.Data.AuteurSaisies.UtilisateurId);

        SessionUtilisateur.Fermer();
        Assert.Null(GenieSoft.Client.Data.AuteurSaisies.UtilisateurId);
    }

    [Theory]
    [InlineData(0, 0, null)]
    [InlineData(3, 0, "3 changements en attente d'envoi")]
    [InlineData(3, 1, "3 changements en attente d'envoi, dont 1 d'un autre compte : il partira quand ce compte se reconnectera en ligne")]
    [InlineData(3, 2, "3 changements en attente d'envoi, dont 2 d'un autre compte : ils partiront quand ce compte se reconnectera en ligne")]
    public void Le_compteur_signale_les_saisies_d_un_autre_compte(int total, int autres, string? attendu) =>
        Assert.Equal(attendu, AppShell.TexteChangementsEnAttente(total, autres));
}
