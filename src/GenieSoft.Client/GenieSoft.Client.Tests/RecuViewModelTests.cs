using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la réécriture du 2026-09-20 (recommandation UX/UI validée) :
/// RecuViewModel affichait jusque-là "Aminata Souleymane" figée. L'identité
/// vient désormais de ContexteRecu.Prochain et de GET /api/recus.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class RecuViewModelTests
{
    private static readonly Guid IdRecu = Guid.NewGuid();
    private static readonly Guid IdEleve = Guid.NewGuid();
    private static readonly Guid IdClasse = Guid.NewGuid();
    private static readonly Guid IdPaiement = Guid.NewGuid();
    private static readonly Guid IdModePaiement = Guid.NewGuid();
    private static readonly Guid IdAnnee = Guid.NewGuid();

    private sealed class FakeRecuRepository : IRecuRepository
    {
        public Task<IReadOnlyList<RecuApiDto>> ObtenirRecusAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<RecuApiDto>>([
                new RecuApiDto(IdRecu, "REC-2026-000042", IdEleve, IdPaiement, 60000m, null, new DateTime(2026, 9, 2), null, false, null),
            ]);
    }

    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>([new EleveApiDto(IdEleve, "NE-0107", "Aminata", "Souleymane", Guid.NewGuid(), true)]);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>([new ClasseApiDto(IdClasse, "3ème A", Guid.NewGuid(), null, IdAnnee, 40, CycleApi.College, TypeEnseignementApi.General, null)]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([new InscriptionApiDto(Guid.NewGuid(), IdEleve, IdAnnee, IdClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive)]);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakePaiementRepository : IPaiementRepository
    {
        public Task<IReadOnlyList<PaiementApiDto>> ObtenirPaiementsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<PaiementApiDto>>([new PaiementApiDto(IdPaiement, IdEleve, Guid.NewGuid(), 60000m, new DateTime(2026, 9, 2), IdModePaiement, null, IdRecu, null)]);
        public Task<Guid> CreerPaiementAsync(CreerPaiementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> CreerPaiementsAsync(CreerPaiementsApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeModePaiementRepository : IModePaiementRepository
    {
        public Task<IReadOnlyList<ModePaiementApiDto>> ObtenirModesPaiementAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ModePaiementApiDto>>([new ModePaiementApiDto(IdModePaiement, "AIRTEL", "Airtel Money", true, null)]);
        public Task<Guid> CreerModePaiementAsync(CreerModePaiementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverModePaiementAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEcheancierRepository : IEcheancierRepository
    {
        public Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EcheancierApiDto>>([new EcheancierApiDto(Guid.NewGuid(), IdEleve, Guid.NewGuid(), Guid.NewGuid(), 60000m, null, 60000m, 0m, StatutEcheancierApi.Solde)]);
        public Task<Guid> CreerEcheancierAsync(CreerEcheancierApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> CreerEcheanciersAsync(CreerEcheanciersApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEcheancierAsync(Guid id, ModifierEcheancierApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<AssignationEleveApiDto>> ObtenirAssignationsParEleveAsync(CancellationToken ct) => throw new NotSupportedException();
    }

    private static RecuViewModel CreerViewModel()
        => new(new FakeRecuRepository(), new FakeEleveRepository(), new FakeClasseRepository(), new FakeInscriptionRepository(),
               new FakePaiementRepository(), new FakeModePaiementRepository(), new FakeEcheancierRepository());

    [Fact]
    public async Task ChargeLidentiteReelleDepuisLeContexte()
    {
        SessionUtilisateur.Fermer();
        ContexteRecu.Prochain = IdRecu;
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var vm = CreerViewModel();
            for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.Equal("Aminata Souleymane", vm.NomEleveAffiche);
            Assert.Equal("NE-0107", vm.MatriculeAffiche);
            Assert.Equal("3ème A", vm.ClasseAffichee);
            Assert.Equal("Airtel Money", vm.ModePaiementAffiche);
            Assert.Equal("REC-2026-000042", vm.NumeroRecuAffiche);
            Assert.Equal("60 000 FCFA", vm.MontantAffiche);
            Assert.Equal("0 FCFA", vm.SoldeRestantAffiche);
            Assert.Null(vm.ErreurChargement);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteRecu.Prochain = null;
        }
    }

    [Fact]
    public async Task SansContexte_affiche_un_message_derreur_honnete()
    {
        SessionUtilisateur.Fermer();
        ContexteRecu.Prochain = null;
        try
        {
            var vm = CreerViewModel();
            for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.NotNull(vm.ErreurChargement);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteRecu.Prochain = null;
        }
    }

    [AvaloniaFact]
    public void ConstructeurParameterless_resout_via_le_conteneur_sans_exception()
    {
        var vm = new RecuViewModel();

        Assert.NotNull(vm);
    }
}
