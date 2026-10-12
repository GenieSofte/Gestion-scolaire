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

        public Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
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

        public Task ModifierEcheancierAsync(Guid id, ModifierEcheancierApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakePaiementRepository : IPaiementRepository
    {
        public IReadOnlyList<PaiementApiDto> Paiements { get; set; } = [];

        public Task<IReadOnlyList<PaiementApiDto>> ObtenirPaiementsAsync(CancellationToken ct)
            => Task.FromResult(Paiements);

        public Task<Guid> CreerPaiementAsync(CreerPaiementApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    [Fact]
    public void ConstructeurDiTestable_se_construit_sans_exception()
    {
        var vm = new ElevesFicheViewModel(
            new FakeEleveRepository(), new FakeStatutEleveRepository(), new FakeInscriptionRepository(),
            new FakeClasseRepository(), new FakeTuteurRepository(), new FakeEleveTuteurRepository(),
            new FakeDocumentEleveRepository(), new FakeTypeDocumentRepository(), new FakeEcheancierRepository(),
            new FakePaiementRepository());

        Assert.NotNull(vm);
    }

    private static ElevesFicheViewModel CreerViewModel(
        EleveLigne eleve, IReadOnlyList<EcheancierApiDto> echeanciers, IReadOnlyList<PaiementApiDto> paiements)
    {
        ContexteFicheEleve.Prochain = eleve;
        return new ElevesFicheViewModel(
            new FakeEleveRepository(), new FakeStatutEleveRepository(), new FakeInscriptionRepository(),
            new FakeClasseRepository(), new FakeTuteurRepository(), new FakeEleveTuteurRepository(),
            new FakeDocumentEleveRepository(), new FakeTypeDocumentRepository(),
            new FakeEcheancierRepository { Echeanciers = echeanciers },
            new FakePaiementRepository { Paiements = paiements });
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
            var vm = CreerViewModel(eleve, [], []);
            await AttendreChargementAsync(vm);

            Assert.True(vm.AucuneSituationFinanciere);
            Assert.Empty(vm.Versements);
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
            var vm = CreerViewModel(eleve, echeanciers, []);
            await AttendreChargementAsync(vm);

            Assert.False(vm.AucuneSituationFinanciere);
            Assert.Equal("180 000", vm.MontantDuAnnuelAffiche);
            Assert.Equal("120 000", vm.MontantPayeAnnuelAffiche);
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
            ], []);
            await AttendreChargementAsync(vm1);

            var eleve2 = new EleveLigne(Guid.NewGuid(), "Boubacar", "Diallo", "M-0002", true);
            var vm2 = CreerViewModel(eleve2,
            [
                new(Guid.NewGuid(), eleve2.Id, Guid.NewGuid(), Guid.NewGuid(), 200_000m, DateTime.Today.AddDays(30), 0m, 200_000m, StatutEcheancierApi.Actif),
            ], []);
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

    /// <summary>Corrige le bug signalé par l'utilisateur (2026-09-30) :
    /// l'onglet Finances ("Voir le reçu") restait 100% démonstratif — le
    /// lien s'affichait même sans aucun paiement réel et ne naviguait
    /// jamais nulle part. Vérifie la construction des lignes (échéancier
    /// soldé -> "Réglé le ..." + reçu, échéancier non soldé -> "À venir" +
    /// échéance) ET que VoirRecuCommand navigue réellement, même patron que
    /// FinancesViewModel.VoirRecuCommand.</summary>
    [Fact]
    public async Task EcheanciersEtPaiementsReels_alimentent_lecheancier_et_le_recu_navigue()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var eleve = new EleveLigne(Guid.NewGuid(), "Awa", "Kader", "M-0001", true);
            var echeancierSoldeId = Guid.NewGuid();
            var recuId = Guid.NewGuid();
            var datePaiement = DateTime.Today.AddMonths(-1);
            var echeanceAVenir = DateTime.Today.AddMonths(1);
            var echeanciers = new List<EcheancierApiDto>
            {
                new(echeancierSoldeId, eleve.Id, Guid.NewGuid(), Guid.NewGuid(), 60_000m, DateTime.Today.AddMonths(-2), 60_000m, 0m, StatutEcheancierApi.Solde),
                new(Guid.NewGuid(), eleve.Id, Guid.NewGuid(), Guid.NewGuid(), 120_000m, echeanceAVenir, 0m, 120_000m, StatutEcheancierApi.Actif),
            };
            var paiements = new List<PaiementApiDto>
            {
                new(Guid.NewGuid(), eleve.Id, echeancierSoldeId, 60_000m, datePaiement, Guid.NewGuid(), null, recuId, null),
            };
            var vm = CreerViewModel(eleve, echeanciers, paiements);
            await AttendreChargementAsync(vm);

            Assert.Equal(2, vm.Versements.Count);

            var ligneSoldee = vm.Versements[0];
            Assert.Equal("Versement 1 sur 2", ligneSoldee.Versement);
            Assert.Equal("60 000 FCFA", ligneSoldee.Montant);
            Assert.Equal($"Réglé le {datePaiement.ToString("d MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"))}", ligneSoldee.StatutTexte);
            Assert.False(ligneSoldee.AVenir);
            Assert.True(ligneSoldee.AvecRecu);
            Assert.Equal(recuId, ligneSoldee.RecuId);

            var ligneAVenir = vm.Versements[1];
            Assert.Equal("Versement 2 sur 2", ligneAVenir.Versement);
            Assert.True(ligneAVenir.AVenir);
            Assert.False(ligneAVenir.AvecRecu);
            Assert.Equal($"échéance {echeanceAVenir.ToString("d MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"))}", ligneAVenir.Echeance);

            string? cleDemandee = null;
            vm.NavigationDemandee += (_, cle) => cleDemandee = cle;

            vm.VoirRecuCommand.Execute(ligneSoldee);

            Assert.Equal(recuId, ContexteRecu.Prochain);
            Assert.Equal("recu", cleDemandee);
        }
        finally
        {
            ContexteRecu.Prochain = null;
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
