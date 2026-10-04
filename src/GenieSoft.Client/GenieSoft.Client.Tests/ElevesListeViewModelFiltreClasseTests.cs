using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre le flux "Voir les élèves d'une classe" (ContexteFiltreClasseEleves)
/// après la revue "équipe pluridisciplinaire" du 2026-10-04 (RAPPORT.md §46) :
/// l'en-tête de page (TexteEnTete) et le titre (TitrePage) reflètent
/// désormais le filtre par classe au lieu de toujours afficher l'effectif
/// total de l'établissement, un échec de la résolution du filtre (Inscriptions)
/// ne fait plus échouer l'écran entier, et un bouton "Retour à {classe}"
/// (ClasseOrigineDisponible/RetournerVersClasseCommand) reste disponible même
/// après avoir retiré le filtre d'affichage — aucun test n'existait pour ce
/// flux avant cette revue.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ElevesListeViewModelFiltreClasseTests
{
    private static readonly Guid IdEleve1 = Guid.NewGuid();
    private static readonly Guid IdEleve2 = Guid.NewGuid();
    private static readonly Guid IdClasse = Guid.NewGuid();

    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>(
            [
                new EleveApiDto(IdEleve1, "M-0001", "Hadiza", "Rabo", Guid.NewGuid(), true),
                new EleveApiDto(IdEleve2, "M-0002", "Oumarou", "Sani", Guid.NewGuid(), false),
            ]);

        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => Task.CompletedTask;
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
        public IReadOnlyList<InscriptionApiDto> Inscriptions { get; set; } = [];
        public Exception? ExceptionALever { get; set; }

        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
        {
            if (ExceptionALever is not null) throw ExceptionALever;
            return Task.FromResult(Inscriptions);
        }

        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private static ElevesListeViewModel CreerViewModelConnecte(FakeInscriptionRepository? inscriptions = null)
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        return new ElevesListeViewModel(new FakeEleveRepository(), new FakeStatutEleveRepository(), inscriptions ?? new FakeInscriptionRepository());
    }

    [Fact]
    public void ArriveeFiltreeParClasseAfficheLeFiltreEtLeTitreCorrects()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var inscriptions = new FakeInscriptionRepository
            {
                Inscriptions = [new InscriptionApiDto(Guid.NewGuid(), IdEleve1, Guid.NewGuid(), IdClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive)],
            };
            ContexteFiltreClasseEleves.Prochain = (IdClasse, "4ème C");

            var vm = CreerViewModelConnecte(inscriptions);

            Assert.True(vm.FiltreClasseActif);
            Assert.True(vm.ClasseOrigineDisponible);
            Assert.Equal("Élèves de 4ème C", vm.TitrePage);
            Assert.Equal("1 élève inscrit dans 4ème C", vm.TexteEnTete);
            Assert.Single(vm.LignesAffichees);
            Assert.Equal("Hadiza Rabo", vm.LignesAffichees[0].Nom);
        }
        finally { SessionUtilisateur.Fermer(); ContexteFiltreClasseEleves.Prochain = null; }
    }

    [Fact]
    public void AucunFiltreDeClasseNAfficheAucunBoutonRetour()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();

            Assert.False(vm.FiltreClasseActif);
            Assert.False(vm.ClasseOrigineDisponible);
            Assert.Equal("Élèves", vm.TitrePage);
            Assert.False(vm.RetournerVersClasseCommand.CanExecute(null));
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void RetirerFiltreClasseRetireLeFiltreMaisGardeLeBoutonRetour()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var inscriptions = new FakeInscriptionRepository
            {
                Inscriptions = [new InscriptionApiDto(Guid.NewGuid(), IdEleve1, Guid.NewGuid(), IdClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive)],
            };
            ContexteFiltreClasseEleves.Prochain = (IdClasse, "4ème C");
            var vm = CreerViewModelConnecte(inscriptions);

            vm.RetirerFiltreClasseCommand.Execute(null);

            Assert.False(vm.FiltreClasseActif);
            Assert.True(vm.ClasseOrigineDisponible);
            Assert.Equal("Élèves", vm.TitrePage);
            Assert.Equal("2 élèves inscrits", vm.TexteEnTete);
            Assert.Equal(2, vm.LignesAffichees.Count);
            Assert.True(vm.RetournerVersClasseCommand.CanExecute(null));
        }
        finally { SessionUtilisateur.Fermer(); ContexteFiltreClasseEleves.Prochain = null; }
    }

    [Fact]
    public void EchecDeLaResolutionDuFiltreNAffecteQueLeFiltrePasLaListeComplete()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var inscriptions = new FakeInscriptionRepository { ExceptionALever = new AppelApiEchoueException("Erreur serveur.") };
            ContexteFiltreClasseEleves.Prochain = (IdClasse, "4ème C");

            var vm = CreerViewModelConnecte(inscriptions);

            Assert.Null(vm.ErreurChargement);
            Assert.Equal(2, vm.Lignes.Count);
            Assert.Equal(2, vm.LignesAffichees.Count);
            Assert.False(vm.FiltreClasseActif);
            Assert.True(vm.ClasseOrigineDisponible);
            Assert.Equal("Impossible d'afficher uniquement les élèves de 4ème C : Erreur serveur.", vm.AvertissementFiltreClasse);
        }
        finally { SessionUtilisateur.Fermer(); ContexteFiltreClasseEleves.Prochain = null; }
    }

    [Fact]
    public void RetournerVersClasseCommandEstDesactivePendantLeChargement()
    {
        SessionUtilisateur.Fermer();
        try
        {
            ContexteFiltreClasseEleves.Prochain = (IdClasse, "4ème C");
            var vm = CreerViewModelConnecte();
            Assert.True(vm.RetournerVersClasseCommand.CanExecute(null));

            vm.EstRetourClasseEnCours = true;
            Assert.False(vm.RetournerVersClasseCommand.CanExecute(null));
        }
        finally { SessionUtilisateur.Fermer(); ContexteFiltreClasseEleves.Prochain = null; }
    }
}
