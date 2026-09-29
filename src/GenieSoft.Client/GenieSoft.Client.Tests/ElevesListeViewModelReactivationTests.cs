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

        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>(
            [
                new EleveApiDto(Guid.NewGuid(), "M-0002", "Oumarou", "Sani", Guid.NewGuid(), false),
            ]);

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
    }

    private sealed class FakeStatutEleveRepositorySansActif : IStatutEleveRepository
    {
        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>(
            [
                new StatutEleveApiDto(Guid.NewGuid(), "INACTIF", "Inactif", true),
            ]);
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
