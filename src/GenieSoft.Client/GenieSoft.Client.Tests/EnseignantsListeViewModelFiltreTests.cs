using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;
using Xunit;

namespace GenieSoft.Client.Tests;

[Collection("État applicatif statique séquentiel")]
public class EnseignantsListeViewModelFiltreTests
{
    private sealed class FakeEnseignantRepository : IEnseignantRepository
    {
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EnseignantApiDto>>(
            [
                new EnseignantApiDto(Guid.NewGuid(), "Zeinabou", "Moussa", Guid.NewGuid(), true, null, null, null, null, null),
                new EnseignantApiDto(Guid.NewGuid(), "Issoufou", "Boubacar", Guid.NewGuid(), false, null, null, null, null, null),
            ]);

        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeStatutEnseignantRepository : IStatutEnseignantRepository
    {
        public Task<IReadOnlyList<StatutEnseignantApiDto>> ObtenirStatutsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEnseignantApiDto>>([]);

        public Task<Guid> CreerStatutEnseignantAsync(CreerStatutEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private static EnseignantsListeViewModel CreerViewModelConnecte()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        return new EnseignantsListeViewModel(new FakeEnseignantRepository(), new FakeStatutEnseignantRepository());
    }

    [Fact]
    public void FiltreTousMontreLesDeuxLignes()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            Assert.Equal(2, vm.LignesAffichees.Count);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void FiltreActifsNeMontreQueLEnseignantActif()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            vm.FiltreStatut = FiltreStatutEnseignant.Actifs;

            Assert.Single(vm.LignesAffichees);
            Assert.True(vm.LignesAffichees[0].Actif);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void FiltreInactifsNeMontreQueLEnseignantInactif()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            vm.FiltreStatut = FiltreStatutEnseignant.Inactifs;

            Assert.Single(vm.LignesAffichees);
            Assert.False(vm.LignesAffichees[0].Actif);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    /// <summary>Remplace SelectionnerUneLigneActiveLOuvertureDeLaFicheComplete
    /// (2026-09-19) : le volet latéral non-modal et OuvrirFicheCompleteCommand
    /// sont retirés le 2026-09-20 au profit d'une vraie modale autonome
    /// (EnseignantApercuViewModel, via ServiceModal). Sélectionner une ligne
    /// déclenche désormais l'ouverture de cette modale — observable ici via
    /// ContexteFicheEnseignant.Prochain, qui reste null tant que la modale
    /// (non fermée dans ce test) n'a pas renvoyé "ouvrir la fiche complète".
    /// La modale elle-même (contenu, résolution du bouton depuis son
    /// DataTemplate) est vérifiée par ailleurs, pas ici.</summary>
    [Fact]
    public void SelectionnerUneLigneOuvreLaModaleDApercu()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            Assert.Null(ServiceModal.Instance.ModalActif);

            vm.LigneConsultee = vm.LignesAffichees[0];

            Assert.IsType<GenieSoft.Client.ViewModels.Modals.EnseignantApercuViewModel>(ServiceModal.Instance.ModalActif);
        }
        finally
        {
            // Referme explicitement la modale : ServiceModal.Instance est un
            // singleton statique partagé entre tests (même précaution que
            // SessionUtilisateur) — la laisser active romprait tout test
            // suivant qui tenterait d'en ouvrir une autre (OuvrirAsync lève
            // si ModalActif n'est pas null).
            if (ServiceModal.Instance.ModalActif is GenieSoft.Client.ViewModels.Modals.EnseignantApercuViewModel modal)
            {
                modal.AnnulerCommand.Execute(null);
            }
            SessionUtilisateur.Fermer();
        }
    }
}
