using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.ViewModels.Stages;
using Xunit;

namespace GenieSoft.Client.Tests;

public class StageViewModelTests
{
    private sealed class FakeStages : IStageRepository
    {
        public CreerStageApiRequest? DerniereCreation;
        public (Guid Id, ModifierStageApiRequest Requete)? DerniereModification;

        public Task<IReadOnlyList<StageApiDto>> ObtenirStagesAsync(Guid? eleveId, Guid? classeId, Guid? anneeScolaireId, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StageApiDto>>([]);

        public Task<Guid> CreerStageAsync(CreerStageApiRequest requete, CancellationToken ct)
        {
            DerniereCreation = requete;
            return Task.FromResult(Guid.NewGuid());
        }

        public Task ModifierStageAsync(Guid stageId, ModifierStageApiRequest requete, CancellationToken ct)
        {
            DerniereModification = (stageId, requete);
            return Task.CompletedTask;
        }

        public Task ArchiverStageAsync(Guid stageId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEleves : IEleveRepository
    {
        public List<EleveApiDto> Items = [];
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EleveApiDto>>(Items);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeClasses : IClasseRepository
    {
        public List<ClasseApiDto> Items = [];
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ClasseApiDto>>(Items);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEnseignants : IEnseignantRepository
    {
        public List<EnseignantApiDto> Items = [];
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EnseignantApiDto>>(Items);
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeInscriptions : IInscriptionRepository
    {
        public List<InscriptionApiDto> Items = [];
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<InscriptionApiDto>>(Items);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAnnees : IAnneeScolaireRepository
    {
        public List<AnneeScolaireApiDto> Items = [];
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>(Items);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    private static (Guid eleveProId, Guid eleveGeneralId, Guid classeProId, Guid classeGeneraleId, Guid profId, Guid anneeId,
        FakeEleves eleves, FakeClasses classes, FakeEnseignants enseignants, FakeInscriptions inscriptions, FakeAnnees annees) JeuDeDonnees()
    {
        var eleveProId = Guid.NewGuid();
        var eleveGeneralId = Guid.NewGuid();
        var classeProId = Guid.NewGuid();
        var classeGeneraleId = Guid.NewGuid();
        var profId = Guid.NewGuid();
        var anneeId = Guid.NewGuid();

        var eleves = new FakeEleves
        {
            Items =
            [
                new(eleveProId, "M-01", "Awa", "Kader", Guid.NewGuid(), true),
                new(eleveGeneralId, "M-02", "Boubacar", "Garba", Guid.NewGuid(), true),
            ],
        };
        var classes = new FakeClasses
        {
            Items =
            [
                new(classeProId, "TCO 3", Guid.NewGuid(), null, anneeId, 30, CycleApi.Lycee, TypeEnseignementApi.Professionnel, null),
                new(classeGeneraleId, "Tle D", Guid.NewGuid(), null, anneeId, 40, CycleApi.Lycee, TypeEnseignementApi.General, null),
            ],
        };
        var enseignants = new FakeEnseignants { Items = [new(profId, "Amadou", "Ibrahim", Guid.NewGuid(), true, null, null, null, null, null)] };
        var inscriptions = new FakeInscriptions
        {
            Items =
            [
                new(Guid.NewGuid(), eleveProId, anneeId, classeProId, TypeInscriptionApi.Reinscription, StatutInscriptionApi.Definitive),
                new(Guid.NewGuid(), eleveGeneralId, anneeId, classeGeneraleId, TypeInscriptionApi.Reinscription, StatutInscriptionApi.Definitive),
            ],
        };
        var annees = new FakeAnnees { Items = [new(anneeId, "2026-2027", DateTime.Today.AddMonths(-3), DateTime.Today.AddMonths(6))] };

        return (eleveProId, eleveGeneralId, classeProId, classeGeneraleId, profId, anneeId, eleves, classes, enseignants, inscriptions, annees);
    }

    private static async Task AttendreChargementAsync(StageViewModel vm)
    {
        for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);
    }

    [Fact]
    public async Task Creation_ne_propose_que_les_eleves_de_filiere_professionnelle()
    {
        var (eleveProId, eleveGeneralId, _, _, _, _, eleves, classes, enseignants, inscriptions, annees) = JeuDeDonnees();
        var vm = new StageViewModel(eleves, classes, enseignants, inscriptions, annees, new FakeStages());
        await AttendreChargementAsync(vm);

        Assert.Single(vm.ElevesDisponibles);
        Assert.Equal(eleveProId, vm.ElevesDisponibles[0].Id);
        Assert.DoesNotContain(vm.ElevesDisponibles, o => o.Id == eleveGeneralId);
    }

    [Fact]
    public async Task Creation_selectionner_un_eleve_renseigne_automatiquement_la_classe()
    {
        var (_, _, _, _, _, _, eleves, classes, enseignants, inscriptions, annees) = JeuDeDonnees();
        var vm = new StageViewModel(eleves, classes, enseignants, inscriptions, annees, new FakeStages());
        await AttendreChargementAsync(vm);

        vm.EleveSelectionne = vm.ElevesDisponibles[0];

        Assert.Equal("TCO 3", vm.ClasseNomAffiche);
    }

    [Fact]
    public async Task EnregistrerAsync_refuse_si_aucun_eleve_selectionne_a_la_creation()
    {
        var (_, _, _, _, profId, _, eleves, classes, enseignants, inscriptions, annees) = JeuDeDonnees();
        var fakeStages = new FakeStages();
        var vm = new StageViewModel(eleves, classes, enseignants, inscriptions, annees, fakeStages);
        await AttendreChargementAsync(vm);

        vm.EnseignantTuteurSelectionne = vm.EnseignantsDisponibles.First();
        vm.NomEntreprise = "Entreprise";
        vm.ThemeStage = "Thème";
        vm.NomMaitreStage = "Maître";
        vm.DateDebut = DateTimeOffset.Now;
        vm.DateFin = DateTimeOffset.Now.AddDays(20);

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.NotNull(vm.MessageErreur);
        Assert.Null(fakeStages.DerniereCreation);
    }

    [Fact]
    public async Task EnregistrerAsync_cree_le_stage_avec_la_classe_deduite_de_linscription()
    {
        var (eleveProId, _, classeProId, _, profId, anneeId, eleves, classes, enseignants, inscriptions, annees) = JeuDeDonnees();
        var fakeStages = new FakeStages();
        var vm = new StageViewModel(eleves, classes, enseignants, inscriptions, annees, fakeStages);
        await AttendreChargementAsync(vm);

        vm.EleveSelectionne = vm.ElevesDisponibles.First(o => o.Id == eleveProId);
        vm.EnseignantTuteurSelectionne = vm.EnseignantsDisponibles.First(o => o.Id == profId);
        vm.NomEntreprise = "Atelier Diallo";
        vm.ThemeStage = "Maintenance";
        vm.NomMaitreStage = "Issoufou";
        vm.DateDebut = new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero);
        vm.DateFin = new DateTimeOffset(2026, 3, 29, 0, 0, 0, TimeSpan.Zero);

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.NotNull(fakeStages.DerniereCreation);
        Assert.Equal(eleveProId, fakeStages.DerniereCreation!.EleveId);
        Assert.Equal(classeProId, fakeStages.DerniereCreation.ClasseId);
        Assert.Equal(anneeId, fakeStages.DerniereCreation.AnneeScolaireId);
        Assert.Equal("Atelier Diallo", fakeStages.DerniereCreation.NomEntreprise);
        Assert.Null(vm.MessageErreur);
    }

    [Fact]
    public async Task Modification_pre_remplit_les_champs_depuis_le_stage_existant()
    {
        var (eleveProId, _, classeProId, _, profId, anneeId, eleves, classes, enseignants, inscriptions, annees) = JeuDeDonnees();
        var stageExistant = new StageApiDto(
            Guid.NewGuid(), eleveProId, classeProId, anneeId, "Atelier Diallo", "Niamey", "Maintenance", profId,
            "Issoufou", "+227 90000000", null, new DateTime(2026, 3, 1), new DateTime(2026, 3, 29), null, 20, null);

        var vm = new StageViewModel(eleves, classes, enseignants, inscriptions, annees, new FakeStages(), stageExistant, "Awa Kader", "TCO 3");
        await AttendreChargementAsync(vm);

        Assert.False(vm.EstCreation);
        Assert.Equal("Awa Kader", vm.EleveNomAffiche);
        Assert.Equal("TCO 3", vm.ClasseNomAffiche);
        Assert.Equal("Atelier Diallo", vm.NomEntreprise);
        Assert.Equal(profId, vm.EnseignantTuteurSelectionne?.Id);
    }

    [Fact]
    public async Task Modification_appelle_ModifierStageAsync()
    {
        var (eleveProId, _, classeProId, _, profId, anneeId, eleves, classes, enseignants, inscriptions, annees) = JeuDeDonnees();
        var stageExistant = new StageApiDto(
            Guid.NewGuid(), eleveProId, classeProId, anneeId, "Atelier Diallo", "Niamey", "Maintenance", profId,
            "Issoufou", null, null, new DateTime(2026, 3, 1), new DateTime(2026, 3, 29), null, 20, null);
        var fakeStages = new FakeStages();

        var vm = new StageViewModel(eleves, classes, enseignants, inscriptions, annees, fakeStages, stageExistant, "Awa Kader", "TCO 3");
        await AttendreChargementAsync(vm);

        vm.NoteFinale = "16.5";
        vm.Appreciation = "Excellent stagiaire.";

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.NotNull(fakeStages.DerniereModification);
        Assert.Equal(stageExistant.Id, fakeStages.DerniereModification!.Value.Id);
        Assert.Equal(16.5m, fakeStages.DerniereModification.Value.Requete.NoteFinale);
        Assert.Equal("Excellent stagiaire.", fakeStages.DerniereModification.Value.Requete.Appreciation);
    }
}
