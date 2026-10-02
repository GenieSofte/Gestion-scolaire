using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Client.Views.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Task 6 : le volet de consultation d'ElevesListeView.axaml. Trois
/// comportements : sélectionner une ligne de la ListBox alimente
/// LigneConsultee (TwoWay sur ListBox.SelectedItem), OuvrirFicheCompleteCommand
/// pose ContexteFicheEleve.Prochain puis demande la navigation
/// "eleves-fiche", et FermerConsultationCommand referme le volet.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ElevesListeViewVoletTests
{
    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>(
            [
                new EleveApiDto(Guid.NewGuid(), "M-0001", "Awa", "Kader", Guid.NewGuid(), true),
                new EleveApiDto(Guid.NewGuid(), "M-0002", "Boubacar", "Diallo", Guid.NewGuid(), true),
            ]);

        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
            => Task.CompletedTask;
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeStatutEleveRepository : IStatutEleveRepository
    {
        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>([]);

        public Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([]);

        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    /// <summary>
    /// Variante avec un statut "ACTIF" configuré, nécessaire pour que
    /// ReactiverAsync puisse aboutir (sinon il s'arrête sur ErreurChargement
    /// avant même d'atteindre ChangerStatutAsync/ChargerElevesAsync).
    /// </summary>
    private sealed class FakeStatutEleveRepositoryAvecActif : IStatutEleveRepository
    {
        public static readonly Guid IdActif = Guid.NewGuid();

        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>(
            [
                new StatutEleveApiDto(IdActif, "ACTIF", "Actif", true),
            ]);

        public Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    [AvaloniaFact]
    public void SelectionnerUneLigneDeLaListBoxOuvreLeVolet()
    {
        SessionUtilisateur.Fermer();
        try
        {
            ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
            var vue = new ElevesListeView();

            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = new ElevesListeViewModel(new FakeEleveRepository(), new FakeStatutEleveRepository(), new FakeInscriptionRepository());
            vue.DataContext = vm;

            var fenetre = new Window { Width = 1200, Height = 700, Content = vue };
            fenetre.Show();
            fenetre.Measure(new Size(1200, 700));
            fenetre.Arrange(new Rect(0, 0, 1200, 700));

            var listeEleves = vue.FindControl<ListBox>("ListeEleves");
            Assert.NotNull(listeEleves);

            listeEleves!.SelectedItem = vm.LignesAffichees[1];

            Assert.Same(vm.LignesAffichees[1], vm.LigneConsultee);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void OuvrirFicheCompleteDefinitLeContexteEtDemandeLaNavigation()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = new ElevesListeViewModel(new FakeEleveRepository(), new FakeStatutEleveRepository(), new FakeInscriptionRepository());
            vm.LigneConsultee = vm.Lignes[0];

            string? cleDemandee = null;
            vm.NavigationDemandee += (_, cle) => cleDemandee = cle;

            vm.OuvrirFicheCompleteCommand.Execute(null);

            Assert.Equal("eleves-fiche", cleDemandee);
            Assert.Same(vm.Lignes[0], ContexteFicheEleve.Prochain);
        }
        finally
        {
            ContexteFicheEleve.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void FermerConsultationRemetLigneConsulteeANull()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = new ElevesListeViewModel(new FakeEleveRepository(), new FakeStatutEleveRepository(), new FakeInscriptionRepository());
            vm.LigneConsultee = vm.Lignes[0];

            vm.FermerConsultationCommand.Execute(null);

            Assert.Null(vm.LigneConsultee);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    /// <summary>
    /// Fix de revue (Important) : ReactiverAsync se termine par
    /// "await ChargerElevesAsync();" qui vide Lignes et le repeuple avec de
    /// TOUT NOUVEAUX EleveLigne — orphelinant LigneConsultee si on ne la
    /// réinitialise pas explicitement. Reproduit le scénario du volet ouvert
    /// sur une ligne, puis "Réactiver" déclenché DEPUIS ce volet : le
    /// rechargement qui s'ensuit doit fermer le volet de façon déterministe
    /// (LigneConsultee == null), plutôt que de compter sur un éventuel
    /// reset implicite de ListBox.SelectedItem par Avalonia.
    /// </summary>
    [Fact]
    public async Task RechargerLaListeApresReactiverReinitialiseLigneConsultee()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = new ElevesListeViewModel(new FakeEleveRepository(), new FakeStatutEleveRepositoryAvecActif(), new FakeInscriptionRepository());
            var ligne = vm.Lignes[0];
            vm.LigneConsultee = ligne;

            // Même déclencheur que le bouton "Réactiver" du volet de
            // consultation (Task 6) : la Command résolue via $parent[UserControl]
            // est la MÊME instance que celle-ci.
            await vm.ReactiverCommand.ExecuteAsync(ligne);

            Assert.Null(vm.LigneConsultee);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
