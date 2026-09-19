using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Classes;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Le volet de consultation de ClassesListeView.axaml (2026-09-20, même
/// patron qu'ElevesListeViewVoletTests/EnseignantsListeViewModelFiltreTests) :
/// sélectionner une carte alimente CarteConsultee (posé par
/// ClassesListeView.axaml.cs, un ItemsControl n'a pas de SelectedItem),
/// OuvrirFicheCompleteCommand pose ContexteFicheClasse.Prochain puis demande
/// la navigation "classes-fiche", et ClassesFicheViewModel consomme ce
/// contexte pour afficher l'identité réelle.
/// </summary>
public class ClassesListeViewModelVoletTests
{
    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>(
            [
                new ClasseApiDto(Guid.NewGuid(), "6ème A", Guid.NewGuid(), null, Guid.NewGuid(), 40, CycleApi.College, TypeEnseignementApi.General),
            ]);

        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private static ClassesListeViewModel CreerViewModelConnecte()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        return new ClassesListeViewModel(new FakeClasseRepository());
    }

    [Fact]
    public void SelectionnerUneCarteActiveLOuvertureDeLaFicheComplete()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            Assert.False(vm.OuvrirFicheCompleteCommand.CanExecute(null));

            vm.CarteConsultee = vm.ClassesCollege[0];

            Assert.True(vm.OuvrirFicheCompleteCommand.CanExecute(null));
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void FermerConsultationReinitialiseCarteConsultee()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            vm.CarteConsultee = vm.ClassesCollege[0];

            vm.FermerConsultationCommand.Execute(null);

            Assert.Null(vm.CarteConsultee);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void OuvrirFicheCompleteTransmetLIdentiteReelleAContexteFicheClasse()
    {
        SessionUtilisateur.Fermer();
        ContexteFicheClasse.Prochain = null;
        try
        {
            var vm = CreerViewModelConnecte();
            var carte = vm.ClassesCollege[0];
            vm.CarteConsultee = carte;

            vm.OuvrirFicheCompleteCommand.Execute(null);

            Assert.Same(carte, ContexteFicheClasse.Prochain);

            var ficheVm = new ClassesFicheViewModel();
            Assert.Equal(carte.Nom, ficheVm.NomAffiche);
            Assert.Equal(carte.TypeEnseignementLibelle, ficheVm.TypeAffiche);
            Assert.Null(ContexteFicheClasse.Prochain);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteFicheClasse.Prochain = null;
        }
    }
}
