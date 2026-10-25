using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Services;
using GenieSoft.Client.ViewModels;
using GenieSoft.Client.ViewModels.Auth;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.Views.Auth;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.ViewModels.Auth;

internal sealed class FauxServiceConditions : IServiceConditionsUtilisation
{
    public bool DoitAccepter { get; set; } = true;
    public Exception? ErreurAcceptation { get; set; }
    public Exception? ErreurLecture { get; set; }
    public int Acceptations { get; private set; }

    public Task<bool> DoitAccepterAsync(CancellationToken ct) =>
        ErreurLecture is not null ? Task.FromException<bool>(ErreurLecture) : Task.FromResult(DoitAccepter);

    public Task AccepterAsync(CancellationToken ct)
    {
        if (ErreurAcceptation is not null) return Task.FromException(ErreurAcceptation);
        Acceptations++;
        DoitAccepter = false;
        return Task.CompletedTask;
    }
}

internal sealed class FausseModale : IServiceModal
{
    public object? DerniereOuverte { get; private set; }

    public object? ModalActif => null;

    public Task<TResult?> OuvrirAsync<TResult>(ModalViewModelBase<TResult> viewModel)
    {
        DerniereOuverte = viewModel;
        return Task.FromResult<TResult?>(default);
    }

    public Task<bool> ConfirmerAsync(string titre, string message, Func<CancellationToken, Task> actionSiConfirme, string texteConfirmer = "Confirmer",
        string texteAnnuler = "Annuler", bool destructif = false) => Task.FromResult(true);
}

/// <summary>Écran « Conditions d'utilisation » montré après la connexion tant que la version en vigueur n'est pas acceptée.</summary>
public class ConditionsUtilisationViewModelTests
{
    [Fact]
    public void Le_texte_complet_et_sa_version_sont_affiches()
    {
        var vm = new ConditionsUtilisationViewModel(new FauxServiceConditions(), new FausseModale());

        Assert.Equal("Conditions générales d'utilisation de GénieSchool", vm.Blocs[0].TexteBrut);
        Assert.Contains(vm.Blocs, b => b.TexteBrut == "Article 15 — Droit applicable et contact");
        Assert.Equal($"Version du {DocumentsLegauxClient.DateConditionsUtilisation}", vm.TexteVersion);
    }

    [Fact]
    public async Task On_ne_peut_accepter_qu_apres_avoir_coche_la_case()
    {
        var service = new FauxServiceConditions();
        var vm = new ConditionsUtilisationViewModel(service, new FausseModale());
        var acceptees = 0;
        vm.ConditionsAcceptees += (_, _) => acceptees++;

        Assert.False(vm.AccepterCommand.CanExecute(null));

        vm.ConditionsLuesEtAcceptees = true;
        Assert.True(vm.AccepterCommand.CanExecute(null));
        await vm.AccepterCommand.ExecuteAsync(null);

        Assert.Equal(1, service.Acceptations);
        Assert.Equal(1, acceptees);
        Assert.Null(vm.MessageErreur);
    }

    [Fact]
    public async Task Un_echec_d_enregistrement_garde_l_ecran_avec_un_message_clair()
    {
        var service = new FauxServiceConditions { ErreurAcceptation = new InvalidOperationException("SQLite Error 5: database is locked") };
        var vm = new ConditionsUtilisationViewModel(service, new FausseModale()) { ConditionsLuesEtAcceptees = true };
        var acceptees = 0;
        vm.ConditionsAcceptees += (_, _) => acceptees++;

        await vm.AccepterCommand.ExecuteAsync(null);

        Assert.Equal(0, acceptees);
        Assert.Equal("Votre acceptation n'a pas pu être enregistrée sur ce poste. Réessayez ; si le problème continue, contactez l'administrateur de votre établissement.",
            vm.MessageErreur);
        Assert.DoesNotContain("SQLite", vm.MessageErreur);
    }

    [Fact]
    public async Task Une_session_expiree_donne_son_propre_message()
    {
        var service = new FauxServiceConditions { ErreurAcceptation = new DomainException("Votre session a expiré. Reconnectez-vous pour accepter les conditions d'utilisation.") };
        var vm = new ConditionsUtilisationViewModel(service, new FausseModale()) { ConditionsLuesEtAcceptees = true };

        await vm.AccepterCommand.ExecuteAsync(null);

        Assert.Equal("Votre session a expiré. Reconnectez-vous pour accepter les conditions d'utilisation.", vm.MessageErreur);
    }

    [Fact]
    public void Refuser_demande_la_deconnexion()
    {
        var vm = new ConditionsUtilisationViewModel(new FauxServiceConditions(), new FausseModale());
        var refusees = 0;
        vm.ConditionsRefusees += (_, _) => refusees++;

        vm.RefuserCommand.Execute(null);

        Assert.Equal(1, refusees);
    }

    [Fact]
    public async Task La_politique_de_confidentialite_s_ouvre_depuis_l_ecran()
    {
        var modale = new FausseModale();
        var vm = new ConditionsUtilisationViewModel(new FauxServiceConditions(), modale);

        await vm.LirePolitiqueConfidentialiteCommand.ExecuteAsync(null);

        var document = Assert.IsType<DocumentLegalViewModel>(modale.DerniereOuverte);
        Assert.Equal("Politique de confidentialité", document.Titre);
        Assert.Contains(document.Blocs, b => b.TexteBrut == "1. Qui est responsable de vos données");
    }
}

public class AiguillageApresConnexionTests
{
    [Theory]
    [InlineData(true, "conditions-utilisation")]
    [InlineData(false, "tableau-de-bord")]
    public async Task Les_conditions_passent_avant_le_tableau_de_bord_tant_qu_elles_ne_sont_pas_acceptees(bool doitAccepter, string attendu)
    {
        Assert.Equal(attendu, await AiguillageApresConnexion.CleEcranAsync(new FauxServiceConditions { DoitAccepter = doitAccepter }));
    }

    [Fact]
    public async Task Si_la_verification_echoue_les_conditions_sont_quand_meme_demandees()
    {
        var service = new FauxServiceConditions { ErreurLecture = new InvalidOperationException("base illisible") };

        Assert.Equal("conditions-utilisation", await AiguillageApresConnexion.CleEcranAsync(service));
    }
}

public class DocumentLegalViewModelTests
{
    [Fact]
    public void Les_deux_documents_s_ouvrent_avec_leur_titre_et_se_ferment()
    {
        var conditions = DocumentLegalViewModel.ConditionsUtilisation();
        var politique = DocumentLegalViewModel.PolitiqueConfidentialite();
        bool? resultat = null;
        politique.Rattacher(r => resultat = r);

        Assert.Equal("Conditions d'utilisation", conditions.Titre);
        Assert.Equal($"Version du {DocumentsLegauxClient.DateConditionsUtilisation}", conditions.SousTitre);
        Assert.Equal("Politique de confidentialité", politique.Titre);
        Assert.DoesNotContain(politique.Blocs, b => b.Type == TypeBlocJuridique.Titre);

        politique.FermerCommand.Execute(null);
        Assert.True(resultat);
    }
}

/// <summary>Accepter mène au tableau de bord ; refuser ferme la session et ramène à la connexion.</summary>
[Collection("État applicatif statique séquentiel")]
public class NavigationConditionsUtilisationTests : IDisposable
{
    public NavigationConditionsUtilisationTests()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Aïcha Moussa", []);
    }

    public void Dispose() => SessionUtilisateur.Fermer();

    [AvaloniaFact]
    public void Refuser_ferme_la_session_et_ramene_a_la_connexion()
    {
        var principal = new MainViewModel();
        principal.EcranSelectionne = principal.Ecrans.Single(e => e.Nom == "Conditions d'utilisation");
        var ecran = Assert.IsType<ConditionsUtilisationView>(principal.EcranActuel);

        ((ConditionsUtilisationViewModel)ecran.DataContext!).RefuserCommand.Execute(null);

        Assert.IsType<ConnexionView>(principal.EcranActuel);
        Assert.False(SessionUtilisateur.EstConnecte);
    }

    [AvaloniaFact]
    public async Task Accepter_mene_au_tableau_de_bord()
    {
        var principal = new MainViewModel();
        principal.EcranSelectionne = principal.Ecrans.Single(e => e.Nom == "Conditions d'utilisation");
        var vm = (ConditionsUtilisationViewModel)((ConditionsUtilisationView)principal.EcranActuel!).DataContext!;

        vm.ConditionsLuesEtAcceptees = true;
        await vm.AccepterCommand.ExecuteAsync(null);

        Assert.Equal("Tableau de bord", principal.EcranSelectionne!.Nom);

        // L'AppShell du tableau de bord s'abonne dès sa construction à des événements statiques (synchronisation, thème) et ne se
        // désabonne qu'en quittant l'affichage : jamais affichée ici, elle resterait abonnée et ferait échouer les tests suivants
        // qui lèvent ces événements depuis leur propre fil. On l'affiche puis on la retire, comme le ferait l'application.
        var fenetre = new Avalonia.Controls.Window { Content = principal.EcranActuel };
        fenetre.Show();
        fenetre.Close();
    }
}

public class MonCompteDocumentsLegauxTests
{
    [Fact]
    public async Task Compte_et_securite_ouvre_les_deux_documents()
    {
        var modale = new FausseModale();
        var vm = new GenieSoft.Client.ViewModels.Parametres.MonCompteViewModel(modal: modale);

        await vm.LireConditionsUtilisationCommand.ExecuteAsync(null);
        Assert.Equal("Conditions d'utilisation", Assert.IsType<DocumentLegalViewModel>(modale.DerniereOuverte).Titre);

        await vm.LirePolitiqueConfidentialiteCommand.ExecuteAsync(null);
        Assert.Equal("Politique de confidentialité", Assert.IsType<DocumentLegalViewModel>(modale.DerniereOuverte).Titre);
    }
}
