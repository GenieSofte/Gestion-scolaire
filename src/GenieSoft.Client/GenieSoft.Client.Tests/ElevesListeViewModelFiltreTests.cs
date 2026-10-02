using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

[Collection("État applicatif statique séquentiel")]
public class ElevesListeViewModelFiltreTests
{
    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>(
            [
                new EleveApiDto(Guid.NewGuid(), "M-0001", "Hadiza", "Rabo", Guid.NewGuid(), true),
                new EleveApiDto(Guid.NewGuid(), "M-0002", "Oumarou", "Sani", Guid.NewGuid(), false),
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

    private static ElevesListeViewModel CreerViewModelConnecte()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        return new ElevesListeViewModel(new FakeEleveRepository(), new FakeStatutEleveRepository(), new FakeInscriptionRepository());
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
    public void FiltreActifsNeMontreQueLElevActif()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            vm.FiltreStatut = FiltreStatutEleve.Actifs;

            Assert.Single(vm.LignesAffichees);
            Assert.True(vm.LignesAffichees[0].Actif);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void FiltreInactifsNeMontreQueLElevInactif()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            vm.FiltreStatut = FiltreStatutEleve.Inactifs;

            Assert.Single(vm.LignesAffichees);
            Assert.False(vm.LignesAffichees[0].Actif);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void TermeRechercheFiltreParNomOuPrenomInsensibleALaCasse()
    {
        // Reproduit le bug réel signalé (#8, 2026-09-30) : la barre de recherche
        // était liée au champ de texte mais ne filtrait jamais rien
        // ("aucun endpoint de recherche encore" — alors qu'un filtre client sur
        // Lignes, déjà chargée en entier, ne demande aucun endpoint).
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();

            vm.TermeRecherche = "hadiza";

            Assert.Single(vm.LignesAffichees);
            Assert.Equal("Hadiza Rabo", vm.LignesAffichees[0].Nom);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void TermeRechercheFiltreParMatricule()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();

            vm.TermeRecherche = "M-0002";

            Assert.Single(vm.LignesAffichees);
            Assert.Equal("Oumarou Sani", vm.LignesAffichees[0].Nom);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void TermeRechercheVideNeFiltreRien()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();

            vm.TermeRecherche = "hadiza";
            vm.TermeRecherche = string.Empty;

            Assert.Equal(2, vm.LignesAffichees.Count);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void TermeRechercheSeCombineAvecFiltreStatut()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();

            vm.FiltreStatut = FiltreStatutEleve.Actifs;
            vm.TermeRecherche = "oumarou";

            Assert.Empty(vm.LignesAffichees);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void LeBlocAttentionMontreLesInactifsQuelQueSoitLeFiltreActif()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            vm.FiltreStatut = FiltreStatutEleve.Actifs;

            Assert.Single(vm.ElevesArchivesRecemment);
            Assert.False(vm.ElevesArchivesRecemment[0].Actif);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
