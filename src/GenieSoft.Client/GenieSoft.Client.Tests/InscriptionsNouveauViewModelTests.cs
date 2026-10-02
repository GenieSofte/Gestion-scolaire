using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Inscriptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre le champ Élève filtrant ajouté à InscriptionsNouveauViewModel le
/// 2026-10-02 (recommandation d'équipe — voir le commentaire de tête du
/// ViewModel) : la liste à plat devenait impraticable au-delà de quelques
/// centaines d'élèves, ElevesFiltres doit donc se recalculer depuis
/// ElevesDisponibles à chaque frappe dans TermeRechercheEleve, sur
/// Nom/Prénom/Matricule, insensible à la casse.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class InscriptionsNouveauViewModelTests
{
    private static readonly Guid IdEtablissement = Guid.NewGuid();
    private static readonly Guid IdAicha = Guid.NewGuid();
    private static readonly Guid IdMoussa = Guid.NewGuid();

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([]);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>([
                new EleveApiDto(IdAicha, "NE-0001", "Aïcha", "Boubacar", Guid.NewGuid(), true),
                new EleveApiDto(IdMoussa, "NE-0002", "Moussa", "Adamou", Guid.NewGuid(), true),
            ]);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>([]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAnneeScolaireRepository : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>([]);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    private static async Task<InscriptionsNouveauViewModel> CreerViewModelPretAsync()
    {
        SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", []);
        var vm = new InscriptionsNouveauViewModel(
            new FakeInscriptionRepository(), new FakeEleveRepository(), new FakeClasseRepository(), new FakeAnneeScolaireRepository());

        for (var i = 0; i < 100 && vm.EstChargementReferences; i++) await Task.Delay(10);
        return vm;
    }

    [Fact]
    public async Task Terme_vide_montre_tous_les_eleves()
    {
        try
        {
            var vm = await CreerViewModelPretAsync();

            Assert.Equal(2, vm.ElevesFiltres.Count);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Filtre_par_prenom_insensible_a_la_casse()
    {
        try
        {
            var vm = await CreerViewModelPretAsync();

            vm.TermeRechercheEleve = "aïCHA";

            Assert.Single(vm.ElevesFiltres);
            Assert.Equal(IdAicha, vm.ElevesFiltres[0].Id);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Filtre_par_matricule()
    {
        try
        {
            var vm = await CreerViewModelPretAsync();

            vm.TermeRechercheEleve = "0002";

            Assert.Single(vm.ElevesFiltres);
            Assert.Equal(IdMoussa, vm.ElevesFiltres[0].Id);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Terme_sans_correspondance_vide_la_liste()
    {
        try
        {
            var vm = await CreerViewModelPretAsync();

            vm.TermeRechercheEleve = "Zoulkifi";

            Assert.Empty(vm.ElevesFiltres);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
}
