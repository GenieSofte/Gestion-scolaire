using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Client.Views.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

[Collection("État applicatif statique séquentiel")]
public class ElevesListeViewModelReactivationTests
{
    private sealed class FakeEleveRepository : IEleveRepository
    {
        public bool ChangerStatutAppele { get; private set; }
        public Guid? DernierStatutDemande { get; private set; }

        /// <summary>Surchargeable (tests Archiver, qui ont besoin d'un élève
        /// ACTIF) — par défaut l'unique élève inactif historique de ce
        /// fichier, pour ne rien changer aux tests Réactiver existants.</summary>
        public IReadOnlyList<EleveApiDto> Eleves { get; set; } =
        [
            new EleveApiDto(Guid.NewGuid(), "M-0002", "Oumarou", "Sani", Guid.NewGuid(), false),
        ];

        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult(Eleves);

        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
        {
            ChangerStatutAppele = true;
            DernierStatutDemande = nouveauStatutId;
            return Task.CompletedTask;
        }

        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeStatutEleveRepository : IStatutEleveRepository
    {
        public static readonly Guid IdActif = Guid.NewGuid();

        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>(
            [
                new StatutEleveApiDto(IdActif, "ACTIF", "Actif", true),
                new StatutEleveApiDto(Guid.NewGuid(), "INACTIF", "Inactif", true),
            ]);

        public Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeStatutEleveRepositorySansActif : IStatutEleveRepository
    {
        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>(
            [
                new StatutEleveApiDto(Guid.NewGuid(), "INACTIF", "Inactif", true, CompteCommeActif: false),
            ]);

        public Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>Établissement dont le statut inactif porte un code
    /// personnalisé ("SUSPENDU") au lieu de l'exacte chaîne "INACTIF" —
    /// reproduit le bug réel signalé (2026-10-02, "pourquoi archiver cet
    /// élève ne fonctionne pas") : aucun seed ni aucune UI ne garantit qu'un
    /// établissement donné possède un statut de code exactement "INACTIF"
    /// ou "ACTIF".</summary>
    private sealed class FakeStatutEleveRepositoryCodePersonnalise : IStatutEleveRepository
    {
        public static readonly Guid IdSuspendu = Guid.NewGuid();
        public static readonly Guid IdAdmis = Guid.NewGuid();

        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>(
            [
                new StatutEleveApiDto(IdAdmis, "ADMIS", "Admis", true, CompteCommeActif: true),
                new StatutEleveApiDto(IdSuspendu, "SUSPENDU", "Suspendu", true, CompteCommeActif: false),
            ]);

        public Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeStatutEleveRepositoryAucunInactif : IStatutEleveRepository
    {
        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>(
            [
                new StatutEleveApiDto(Guid.NewGuid(), "ADMIS", "Admis", true, CompteCommeActif: true),
            ]);

        public Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([]);

        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    [Fact]
    public async Task ReactiverAsyncAppelleChangerStatutAvecLeStatutActifPuisRecharge()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var repoEleves = new FakeEleveRepository();
            var vm = new ElevesListeViewModel(repoEleves, new FakeStatutEleveRepository(), new FakeInscriptionRepository());
            var ligne = vm.Lignes.Single();

            await vm.ReactiverCommand.ExecuteAsync(ligne);

            Assert.True(repoEleves.ChangerStatutAppele);
            Assert.Equal(FakeStatutEleveRepository.IdActif, repoEleves.DernierStatutDemande);
            Assert.False(ligne.EstEnCoursDeReactivation);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task ReactiverAsyncSansStatutActifConfigureSignaleUneErreurSansAppelerLApi()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var repoEleves = new FakeEleveRepository();
            var vm = new ElevesListeViewModel(repoEleves, new FakeStatutEleveRepositorySansActif(), new FakeInscriptionRepository());
            var ligne = vm.Lignes.Single();

            await vm.ReactiverCommand.ExecuteAsync(ligne);

            Assert.False(repoEleves.ChangerStatutAppele);
            Assert.NotNull(vm.ErreurChargement);
            Assert.False(ligne.EstEnCoursDeReactivation);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    /// <summary>Même bug que ArchiverAsync, symétrique : le statut actif de
    /// cet établissement s'appelle "Admis" (code "ADMIS"), pas "ACTIF".</summary>
    [Fact]
    public async Task ReactiverAsyncAvecUnCodeDeStatutPersonnaliseUtiliseCompteCommeActif()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var repoEleves = new FakeEleveRepository();
            var vm = new ElevesListeViewModel(repoEleves, new FakeStatutEleveRepositoryCodePersonnalise(), new FakeInscriptionRepository());
            var ligne = vm.Lignes.Single();

            await vm.ReactiverCommand.ExecuteAsync(ligne);

            Assert.True(repoEleves.ChangerStatutAppele);
            Assert.Equal(FakeStatutEleveRepositoryCodePersonnalise.IdAdmis, repoEleves.DernierStatutDemande);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    /// <summary>Reproduit précisément le bug signalé par l'utilisateur
    /// (2026-10-02, "pourquoi archiver cet élève ne fonctionne pas") :
    /// le statut inactif de cet établissement s'appelle "Suspendu" (code
    /// "SUSPENDU"), pas "INACTIF" — avant ce correctif, ArchiverAsync ne
    /// cherchait QUE le code exact "INACTIF" et échouait donc
    /// systématiquement dans ce cas, pourtant parfaitement légitime
    /// (StatutEleve.CompteCommeActif = false). Aucun test n'existait pour
    /// ArchiverAsync avant cette revue, succès ou échec.</summary>
    [Fact]
    public async Task ArchiverAsyncAvecUnCodeDeStatutPersonnaliseUtiliseCompteCommeActif()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var repoEleves = new FakeEleveRepository
            {
                Eleves = [new EleveApiDto(Guid.NewGuid(), "M-0003", "Fatima", "Souley", Guid.NewGuid(), true)],
            };
            var vm = new ElevesListeViewModel(repoEleves, new FakeStatutEleveRepositoryCodePersonnalise(), new FakeInscriptionRepository());
            var ligne = vm.Lignes.Single();

            // ArchiverAsync attend que la modale de confirmation se ferme
            // (ServiceModal.ConfirmerAsync) : ne pas l'attendre tout de
            // suite, sous peine de bloquer indéfiniment avant même que la
            // modale n'ait pu s'ouvrir.
            var tache = vm.ArchiverCommand.ExecuteAsync(ligne);
            var confirmation = Assert.IsType<GenieSoft.Client.ViewModels.Modals.ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await confirmation.ConfirmerCommand.ExecuteAsync(null);
            await tache;

            Assert.True(repoEleves.ChangerStatutAppele);
            Assert.Equal(FakeStatutEleveRepositoryCodePersonnalise.IdSuspendu, repoEleves.DernierStatutDemande);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is GenieSoft.Client.ViewModels.Modals.ConfirmationViewModel modalRestante)
                modalRestante.AnnulerCommand.Execute(null);
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task ArchiverAsyncSansAucunStatutInactifSignaleUneErreurSansAppelerLApi()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var repoEleves = new FakeEleveRepository
            {
                Eleves = [new EleveApiDto(Guid.NewGuid(), "M-0003", "Fatima", "Souley", Guid.NewGuid(), true)],
            };
            var vm = new ElevesListeViewModel(repoEleves, new FakeStatutEleveRepositoryAucunInactif(), new FakeInscriptionRepository());
            var ligne = vm.Lignes.Single();

            _ = vm.ArchiverCommand.ExecuteAsync(ligne); // la modale reste ouverte sur un échec : ne jamais attendre cette tâche ici.
            var confirmation = Assert.IsType<GenieSoft.Client.ViewModels.Modals.ConfirmationViewModel>(ServiceModal.Instance.ModalActif);
            await confirmation.ConfirmerCommand.ExecuteAsync(null);

            Assert.False(repoEleves.ChangerStatutAppele);
            Assert.Equal("Aucun statut inactif n'est configuré pour cet établissement — impossible d'archiver.", confirmation.MessageErreur);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is GenieSoft.Client.ViewModels.Modals.ConfirmationViewModel modalRestante)
                modalRestante.AnnulerCommand.Execute(null);
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>
    /// Même patron que ElevesListeViewFlyoutTests.LeBoutonArchiverDuFlyoutResoutSaCommandeViaElementName
    /// (revue finale du ModalHost, Fix 7), adapté au bouton "Réactiver" du
    /// bloc attention (Task 5). Contrairement au bouton "Archiver", celui-ci
    /// vit DIRECTEMENT dans l'arbre visuel de la page (ItemsControl
    /// "ListeAttention"), pas dans le Popup d'un Flyout — mais la Command se
    /// résout de la même façon fragile, via
    /// <c>((vm:ElevesListeViewModel)DataContext).ReactiverCommand, ElementName=ListeAttention</c>,
    /// donc la même preuve d'exécution s'impose : la compilation XAML valide
    /// la syntaxe, jamais que NameScope retrouve réellement "ListeAttention"
    /// à l'exécution depuis le DataTemplate de l'ItemsControl.
    /// </summary>
    [AvaloniaFact]
    public void LeBoutonReactiverDuBlocAttentionResoutSaCommandeViaElementName()
    {
        SessionUtilisateur.Fermer();
        try
        {
            // Même contournement que ElevesListeViewFlyoutTests : évite le
            // FileNotFoundException de ServiceEleves() par défaut (pas de
            // client.settings.json à côté du binaire de test).
            ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());

            var vue = new ElevesListeView();

            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var repoEleves = new FakeEleveRepository();
            var vm = new ElevesListeViewModel(repoEleves, new FakeStatutEleveRepository(), new FakeInscriptionRepository());
            Assert.Single(vm.ElevesArchivesRecemment);

            vue.DataContext = vm;

            // Le bloc attention est replié par défaut (BlocAttentionDeplie =
            // false) : le déplier réellement via sa Command, comme le ferait
            // un clic sur "N élève(s) archivé(s) récemment", pour matérialiser
            // l'ItemsControl "ListeAttention" et évaluer ses bindings.
            vm.BasculerBlocAttentionCommand.Execute(null);
            Assert.True(vm.BlocAttentionDeplie);

            var fenetre = new Window { Width = 900, Height = 600, Content = vue };
            fenetre.Show();
            fenetre.Measure(new Size(900, 600));
            fenetre.Arrange(new Rect(0, 0, 900, 600));

            var listeAttention = vue.FindControl<ItemsControl>("ListeAttention");
            Assert.NotNull(listeAttention);

            var texteReactiver = listeAttention!.GetVisualDescendants()
                .OfType<TextBlock>()
                .FirstOrDefault(t => t.Text == "Réactiver");
            Assert.True(texteReactiver is not null,
                "Aucun TextBlock \"Réactiver\" trouvé dans l'ItemsControl \"ListeAttention\" déplié.");

            // Content="Réactiver" du Button rend un TextBlock généré : remonter
            // jusqu'au Button ancêtre, comme pour "Archiver" (dont le
            // TextBlock, lui, est explicite dans un StackPanel).
            var boutonReactiver = texteReactiver!.GetVisualAncestors().OfType<Button>().FirstOrDefault();
            Assert.True(boutonReactiver is not null,
                "Le TextBlock \"Réactiver\" n'est enveloppé par aucun Button ancêtre.");

            Assert.NotNull(boutonReactiver!.Command);
            Assert.Same(vm.ReactiverCommand, boutonReactiver.Command);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
}
