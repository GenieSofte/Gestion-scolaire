using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Auth;
using GenieSoft.Client.Views.Auth;
using Xunit;

namespace GenieSoft.Client.Tests.ViewModels.Auth;

/// <summary>Écran « Mot de passe oublié » (lot 2) : un administrateur reprend son compte avec un code de secours.</summary>
[Collection("État applicatif statique séquentiel")]
public class MotDePasseOublieViewModelTests
{
    private const string MotDePasseValable = "Baobab-Fleuve-Niger-27";

    private sealed class FausseRecuperation : IServiceRecuperationCompte
    {
        public Exception? Echec { get; set; }
        public int Restants { get; set; } = 9;
        public List<(string Identifiant, string Code, string NouveauMotDePasse)> Appels { get; } = [];

        public Task<int> RecupererAsync(string nomUtilisateur, string codeSecours, string nouveauMotDePasse, CancellationToken ct)
        {
            Appels.Add((nomUtilisateur, codeSecours, nouveauMotDePasse));
            return Echec is { } e ? Task.FromException<int>(e) : Task.FromResult(Restants);
        }
    }

    private sealed class FauxEtablissement : IEtablissementRepository
    {
        public Task<EtablissementApiDto> ObtenirEtablissementAsync(CancellationToken ct) => Task.FromResult(new EtablissementApiDto(
            Guid.NewGuid(), "Lycée Dan Kassawa", SecteurApi.Public, "Maradi", "Maradi", null, null, null, null, null, null, 10m, 5, 45, false, true));

        public Task ModifierIdentiteAsync(ModifierIdentiteEtablissementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierParametresAcademiquesAsync(ModifierParametresAcademiquesEtablissementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FaussesAnnees : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([]);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FauxJournal : IJournalSynchronisationRepository
    {
        public Task<DateTime?> ObtenirDerniereSynchronisationReussieAsync(CancellationToken ct) => Task.FromResult<DateTime?>(null);
    }

    private static MotDePasseOublieViewModel Creer(FausseRecuperation recuperation) =>
        new(recuperation, new FauxEtablissement(), new FaussesAnnees(), new FauxJournal());

    private static MotDePasseOublieViewModel Remplir(MotDePasseOublieViewModel vm, string code = "k7f3 9qmx 2rta")
    {
        vm.Identifiant = "  a.admin ";
        vm.CodeSecours = code;
        vm.NouveauMotDePasse = MotDePasseValable;
        vm.ConfirmerMotDePasse = MotDePasseValable;
        return vm;
    }

    [Fact]
    public void Le_panneau_de_gauche_montre_le_vrai_etablissement()
    {
        var vm = Creer(new FausseRecuperation());

        Assert.Equal("Lycée Dan Kassawa", vm.NomEtablissement);
        Assert.Equal("Maradi, Maradi", vm.LocalisationEtablissement);
        Assert.Equal("Aucune synchronisation effectuée.", vm.TexteDerniereSynchronisation);
    }

    [Fact]
    public async Task Une_saisie_incomplete_n_envoie_rien_et_chaque_champ_dit_ce_qui_manque()
    {
        var recuperation = new FausseRecuperation();
        var vm = Creer(recuperation);
        vm.CodeSecours = "K7F3-9QMX";
        vm.NouveauMotDePasse = "court";

        await vm.ReinitialiserMotDePasseCommand.ExecuteAsync(null);

        Assert.Empty(recuperation.Appels);
        Assert.Equal("Saisissez votre identifiant de connexion.", vm.IdentifiantErreur);
        Assert.Equal("Un code de secours compte 12 caractères, par exemple K7F3-9QMX-2RTA.", vm.CodeSecoursErreur);
        Assert.NotNull(vm.NouveauMotDePasseErreur);
    }

    [Fact]
    public async Task Une_confirmation_differente_est_signalee_sous_la_confirmation()
    {
        var recuperation = new FausseRecuperation();
        var vm = Remplir(Creer(recuperation));
        vm.ConfirmerMotDePasse = MotDePasseValable + "x";

        await vm.ReinitialiserMotDePasseCommand.ExecuteAsync(null);

        Assert.Empty(recuperation.Appels);
        Assert.Equal("Les deux mots de passe ne correspondent pas.", vm.ConfirmerMotDePasseErreur);
    }

    [Fact]
    public async Task Les_criteres_se_cochent_au_fil_de_la_frappe()
    {
        var vm = Creer(new FausseRecuperation());
        Assert.All(vm.Criteres, c => Assert.False(c.Satisfait));

        vm.NouveauMotDePasse = MotDePasseValable;

        Assert.All(vm.Criteres, c => Assert.True(c.Satisfait));
        await Task.CompletedTask;
    }

    [Fact]
    public async Task Une_reussite_vide_les_secrets_et_donne_le_nombre_de_codes_restants()
    {
        var recuperation = new FausseRecuperation { Restants = 9 };
        var vm = Remplir(Creer(recuperation));

        await vm.ReinitialiserMotDePasseCommand.ExecuteAsync(null);

        Assert.Equal(("a.admin", "k7f3 9qmx 2rta", MotDePasseValable), recuperation.Appels.Single());
        Assert.True(vm.EstReussi);
        Assert.Equal("Votre mot de passe a été changé. Il vous reste 9 codes de secours.", vm.MessageReussite);
        Assert.Null(vm.ConseilCodesRestants);
        Assert.Equal(string.Empty, vm.CodeSecours);
        Assert.Equal(string.Empty, vm.NouveauMotDePasse);
        Assert.Equal(string.Empty, vm.ConfirmerMotDePasse);
    }

    [Theory]
    [InlineData(3, "Votre mot de passe a été changé. Il vous reste 3 codes de secours.")]
    [InlineData(1, "Votre mot de passe a été changé. Il vous reste 1 code de secours.")]
    [InlineData(0, "Votre mot de passe a été changé. C'était votre dernier code de secours.")]
    public async Task Quand_il_reste_peu_de_codes_l_ecran_conseille_d_en_generer(int restants, string message)
    {
        var vm = Remplir(Creer(new FausseRecuperation { Restants = restants }));

        await vm.ReinitialiserMotDePasseCommand.ExecuteAsync(null);

        Assert.Equal(message, vm.MessageReussite);
        Assert.NotNull(vm.ConseilCodesRestants);
    }

    [Fact]
    public async Task Un_code_refuse_s_affiche_sous_le_code_qui_est_efface_le_reste_de_la_saisie_est_garde()
    {
        var vm = Remplir(Creer(new FausseRecuperation { Echec = new RecuperationCompteException("Identifiant ou code de secours incorrect.", surLaSaisie: true) }));

        await vm.ReinitialiserMotDePasseCommand.ExecuteAsync(null);

        Assert.False(vm.EstReussi);
        Assert.Equal("Identifiant ou code de secours incorrect.", vm.CodeSecoursErreur);
        Assert.Equal(string.Empty, vm.CodeSecours);
        Assert.Equal("  a.admin ", vm.Identifiant);
        Assert.Null(vm.MessageErreur);
    }

    [Fact]
    public async Task Hors_ligne_le_message_le_dit_dans_le_bandeau()
    {
        var vm = Remplir(Creer(new FausseRecuperation { Echec = new RecuperationCompteException(ServiceRecuperationCompte.MessageHorsLigne, surLaSaisie: false) }));

        await vm.ReinitialiserMotDePasseCommand.ExecuteAsync(null);

        Assert.Equal(ServiceRecuperationCompte.MessageHorsLigne, vm.MessageErreur);
        Assert.Null(vm.CodeSecoursErreur);
    }

    [Fact]
    public void Retour_a_la_connexion_est_demande_a_l_ecran_hote()
    {
        var vm = Creer(new FausseRecuperation());
        var demandes = 0;
        vm.RetourConnexionDemande += (_, _) => demandes++;

        vm.RetourConnexionCommand.Execute(null);

        Assert.Equal(1, demandes);
    }

    [AvaloniaFact]
    public void La_vue_masque_les_mots_de_passe_et_s_adapte_a_un_ecran_etroit()
    {
        var vm = Creer(new FausseRecuperation());
        var vue = new MotDePasseOublieView { DataContext = vm };
        var fenetre = new Window { Width = 1200, Height = 900, Content = vue };
        fenetre.Show();
        try
        {
            vm.NouveauMotDePasse = MotDePasseValable;
            vm.ConfirmerMotDePasse = MotDePasseValable;
            for (var i = 0; i < 3; i++) fenetre.UpdateLayout();

            foreach (var saisie in vue.GetVisualDescendants().OfType<TextBox>().Where(t => t.Text == MotDePasseValable))
            {
                var presentateur = saisie.GetVisualDescendants().OfType<TextPresenter>().Single();
                Assert.Equal('•', presentateur.PasswordChar);
            }

            var panneau = vue.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PanneauMarque");
            Assert.True(panneau.IsVisible);

            fenetre.Close();

            // Petit écran : une fenêtre ouverte directement à 400 px (le simulateur ne redimensionne pas une fenêtre déjà affichée).
            var vueEtroite = new MotDePasseOublieView { DataContext = Creer(new FausseRecuperation()) };
            fenetre = new Window { Width = 400, Height = 900, Content = vueEtroite };
            fenetre.Show();
            for (var i = 0; i < 3; i++) fenetre.UpdateLayout();
            Assert.False(vueEtroite.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PanneauMarque").IsVisible);
            var vmEtroit = (MotDePasseOublieViewModel)vueEtroite.DataContext!;
            var bouton = vueEtroite.GetVisualDescendants().OfType<Button>().Single(b => ReferenceEquals(b.Command, vmEtroit.ReinitialiserMotDePasseCommand));
            Assert.True(bouton.Bounds.Width is > 0 and <= 400, $"Bouton de {bouton.Bounds.Width} px dans un écran de 400 px.");
        }
        finally
        {
            fenetre.Close();
        }
    }
}
