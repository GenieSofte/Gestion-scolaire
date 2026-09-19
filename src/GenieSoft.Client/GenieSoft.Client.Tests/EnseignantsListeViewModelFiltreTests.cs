using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;
using Xunit;

namespace GenieSoft.Client.Tests;

public class EnseignantsListeViewModelFiltreTests
{
    private sealed class FakeEnseignantRepository : IEnseignantRepository
    {
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EnseignantApiDto>>(
            [
                new EnseignantApiDto(Guid.NewGuid(), "Zeinabou", "Moussa", Guid.NewGuid(), true),
                new EnseignantApiDto(Guid.NewGuid(), "Issoufou", "Boubacar", Guid.NewGuid(), false),
            ]);

        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private static EnseignantsListeViewModel CreerViewModelConnecte()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        return new EnseignantsListeViewModel(new FakeEnseignantRepository());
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

    [Fact]
    public void SelectionnerUneLigneActiveLOuvertureDeLaFicheComplete()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            Assert.False(vm.OuvrirFicheCompleteCommand.CanExecute(null));

            vm.LigneConsultee = vm.LignesAffichees[0];

            Assert.True(vm.OuvrirFicheCompleteCommand.CanExecute(null));
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
