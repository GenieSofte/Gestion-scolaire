using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Filet de sécurité minimal avant le recâblage sur le conteneur DI
/// (2026-09-28) : aucune couverture n'existait jusqu'ici pour
/// ElevesFicheViewModel. Ne couvre pas le comportement de l'écran (hors
/// périmètre de ce lot), seulement que le constructeur DI-testable et le
/// constructeur parameterless (résolu via ConteneurApplication) se
/// construisent sans exception.
///
/// Étendu le 2026-09-30 (bug signalé par l'utilisateur : "Situation
/// financière" identique pour tous les élèves) avec une couverture réelle
/// d'AppliquerSituationFinanciere — d'où [Collection], ces nouveaux tests
/// touchent SessionUtilisateur/ContexteFicheEleve (état statique partagé),
/// même précaution que ElevesListeViewVoletTests.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ElevesFicheViewModelTests
{
    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>([]);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeStatutEleveRepository : IStatutEleveRepository
    {
        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>([]);
    }

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([]);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>([]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeTuteurRepository : ITuteurRepository
    {
        public Task<IReadOnlyList<TuteurApiDto>> ObtenirTuteursAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<TuteurApiDto>>([]);
        public Task<Guid> CreerTuteurAsync(CreerTuteurApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeEleveTuteurRepository : IEleveTuteurRepository
    {
        public Task<IReadOnlyList<EleveTuteurApiDto>> ObtenirElevesTuteursAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveTuteurApiDto>>([]);
        public Task<Guid> CreerEleveTuteurAsync(CreerEleveTuteurApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeDocumentEleveRepository : IDocumentEleveRepository
    {
        public Task<IReadOnlyList<DocumentEleveApiDto>> ObtenirDocumentsEleveAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<DocumentEleveApiDto>>([]);
    }

    private sealed class FakeTypeDocumentRepository : ITypeDocumentRepository
    {
        public Task<IReadOnlyList<TypeDocumentApiDto>> ObtenirTypesDocumentAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<TypeDocumentApiDto>>([]);
    }

    private sealed class FakeEcheancierRepository : IEcheancierRepository
    {
        public IReadOnlyList<EcheancierApiDto> Echeanciers { get; set; } = [];

        public Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct)
            => Task.FromResult(Echeanciers);

        public Task<Guid> CreerEcheancierAsync(CreerEcheancierApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    [Fact]
    public void ConstructeurDiTestable_se_construit_sans_exception()
    {
        var vm = new ElevesFicheViewModel(
            new FakeEleveRepository(), new FakeStatutEleveRepository(), new FakeInscriptionRepository(),
            new FakeClasseRepository(), new FakeTuteurRepository(), new FakeEleveTuteurRepository(),
            new FakeDocumentEleveRepository(), new FakeTypeDocumentRepository(), new FakeEcheancierRepository());

        Assert.NotNull(vm);
    }

    private static ElevesFicheViewModel CreerViewModel(EleveLigne eleve, IReadOnlyList<EcheancierApiDto> echeanciers)
    {
        ContexteFicheEleve.Prochain = eleve;
        return new ElevesFicheViewModel(
            new FakeEleveRepository(), new FakeStatutEleveRepository(), new FakeInscriptionRepository(),
            new FakeClasseRepository(), new FakeTuteurRepository(), new FakeEleveTuteurRepository(),
            new FakeDocumentEleveRepository(), new FakeTypeDocumentRepository(),
            new FakeEcheancierRepository { Echeanciers = echeanciers });
    }

    private static async Task AttendreChargementAsync(ElevesFicheViewModel vm)
    {
        for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);
    }

    [Fact]
    public async Task AucunEcheancier_affiche_letat_vide()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var eleve = new EleveLigne(Guid.NewGuid(), "Awa", "Kader", "M-0001", true);
            var vm = CreerViewModel(eleve, []);
            await AttendreChargementAsync(vm);

            Assert.True(vm.AucuneSituationFinanciere);
        }
        finally
        {
            ContexteFicheEleve.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Corrige le bug signalé par l'utilisateur (2026-09-30) :
    /// "Situation financière" restait identique pour tous les élèves.
    /// Vérifie que les montants/le statut viennent bien des échéanciers
    /// réels de CET élève (GET /api/echeanciers filtré par EleveId), avec
    /// les mêmes seuils de statut que PaiementLigne.Statut : échéance
    /// future + paiement partiel -> "À jour".</summary>
    [Fact]
    public async Task EcheanciersReels_alimentent_la_situation_financiere()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var eleve = new EleveLigne(Guid.NewGuid(), "Awa", "Kader", "M-0001", true);
            var echeanceFuture = DateTime.Today.AddMonths(2);
            var echeanciers = new List<EcheancierApiDto>
            {
                new(Guid.NewGuid(), eleve.Id, Guid.NewGuid(), Guid.NewGuid(), 120_000m, DateTime.Today.AddMonths(-1), 120_000m, 0m, StatutEcheancierApi.Solde),
                new(Guid.NewGuid(), eleve.Id, Guid.NewGuid(), Guid.NewGuid(), 60_000m, echeanceFuture, 0m, 60_000m, StatutEcheancierApi.Actif),
            };
            var vm = CreerViewModel(eleve, echeanciers);
            await AttendreChargementAsync(vm);

            Assert.False(vm.AucuneSituationFinanciere);
            Assert.Equal("180 000", vm.MontantDuAnnuelAffiche);
            Assert.Equal("120 000 FCFA réglés sur 180 000 FCFA · 1 versement sur 2", vm.TexteResumePaiement);
            Assert.Equal("À jour", vm.StatutFinancierLibelle);
            Assert.True(vm.EstFinancesAJour);
            Assert.Equal("60 000 FCFA", vm.MontantProchaineEcheanceAffiche);
            Assert.Equal($" — {echeanceFuture.ToString("d MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"))}", vm.TexteProchaineEcheanceSuffixe);
        }
        finally
        {
            ContexteFicheEleve.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Preuve directe du bug rapporté : deux élèves différents,
    /// consultés l'un après l'autre, doivent afficher des situations
    /// financières DIFFÉRENTES (avant ce correctif, la carte était
    /// 100% démonstrative, donc identique quel que soit l'élève).</summary>
    [Fact]
    public async Task DeuxElevesDifferents_ont_des_situations_financieres_differentes()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);

            var eleve1 = new EleveLigne(Guid.NewGuid(), "Awa", "Kader", "M-0001", true);
            var vm1 = CreerViewModel(eleve1,
            [
                new(Guid.NewGuid(), eleve1.Id, Guid.NewGuid(), Guid.NewGuid(), 100_000m, null, 100_000m, 0m, StatutEcheancierApi.Solde),
            ]);
            await AttendreChargementAsync(vm1);

            var eleve2 = new EleveLigne(Guid.NewGuid(), "Boubacar", "Diallo", "M-0002", true);
            var vm2 = CreerViewModel(eleve2,
            [
                new(Guid.NewGuid(), eleve2.Id, Guid.NewGuid(), Guid.NewGuid(), 200_000m, DateTime.Today.AddDays(30), 0m, 200_000m, StatutEcheancierApi.Actif),
            ]);
            await AttendreChargementAsync(vm2);

            Assert.Equal("100 000", vm1.MontantDuAnnuelAffiche);
            Assert.Equal("200 000", vm2.MontantDuAnnuelAffiche);
            Assert.NotEqual(vm1.MontantDuAnnuelAffiche, vm2.MontantDuAnnuelAffiche);
            Assert.NotEqual(vm1.TexteResumePaiement, vm2.TexteResumePaiement);
        }
        finally
        {
            ContexteFicheEleve.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }

    [AvaloniaFact]
    public void ConstructeurParameterless_resout_via_le_conteneur_sans_exception()
    {
        var vm = new ElevesFicheViewModel();

        Assert.NotNull(vm);
    }
}
