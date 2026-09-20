using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la réécriture du 2026-09-20 (recommandation UX/UI validée) : Secteur
/// (lecture seule, fixé à l'Amorçage), Types d'enseignement actifs
/// (activation réelle et définitive), Filières professionnelles et Grille
/// tarifaire (Secteur × Type d'enseignement) sont désormais réels — le reste
/// de l'écran (Trimestres, Types d'évaluation, Sécurité, Apparence) reste
/// hors périmètre de ce lot.
/// </summary>
public class ParametresViewModelTests
{
    private static readonly Guid IdTypeFrais = Guid.NewGuid();
    private static readonly Guid IdPeriodeFrais = Guid.NewGuid();
    private static readonly Guid IdTypeFiliere = Guid.NewGuid();

    private sealed class FakeEtablissementRepository : IEtablissementRepository
    {
        public EtablissementApiDto Etablissement { get; set; } = new(
            Guid.NewGuid(), "Complexe Scolaire Le Sahel", SecteurApi.Prive, "Niamey", null, "+22790000000", "contact@sahel.ne",
            null, "Amadou Sahel", "Directeur", "AG-2026-001");

        public ModifierIdentiteEtablissementApiRequest? DerniereModification { get; private set; }

        public Task<EtablissementApiDto> ObtenirEtablissementAsync(CancellationToken ct) => Task.FromResult(Etablissement);

        public Task ModifierIdentiteAsync(ModifierIdentiteEtablissementApiRequest requete, CancellationToken ct)
        {
            DerniereModification = requete;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeTypeEnseignementRepository : IEtablissementTypeEnseignementRepository
    {
        private readonly List<TypeEnseignementActifApiDto> _actifs = [];
        public bool EchouerActivation { get; set; }

        public Task<IReadOnlyList<TypeEnseignementActifApiDto>> ObtenirTypesEnseignementActifsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<TypeEnseignementActifApiDto>>(_actifs.ToList());

        public Task<Guid> ActiverTypeEnseignementAsync(ActiverTypeEnseignementApiRequest requete, CancellationToken ct)
        {
            if (EchouerActivation) throw new AppelApiEchoueException("Déjà activé.");
            var dto = new TypeEnseignementActifApiDto(Guid.NewGuid(), requete.TypeEnseignement, DateTime.UtcNow);
            _actifs.Add(dto);
            return Task.FromResult(dto.Id);
        }
    }

    private sealed class FakeTypeFiliereRepository : ITypeFiliereRepository
    {
        public List<TypeFiliereApiDto> Types { get; } = [];

        public Task<IReadOnlyList<TypeFiliereApiDto>> ObtenirTypesFilieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<TypeFiliereApiDto>>(Types.ToList());

        public Task<Guid> CreerTypeFiliereAsync(CreerTypeFiliereApiRequest requete, CancellationToken ct)
        {
            var dto = new TypeFiliereApiDto(Guid.NewGuid(), requete.Code, requete.Nom, Systeme: false);
            Types.Add(dto);
            return Task.FromResult(dto.Id);
        }
    }

    private sealed class FakeFiliereRepository : IFiliereRepository
    {
        public List<FiliereApiDto> Filieres { get; } = [];

        public Task<IReadOnlyList<FiliereApiDto>> ObtenirFilieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<FiliereApiDto>>(Filieres.ToList());

        public Task<Guid> CreerFiliereAsync(CreerFiliereApiRequest requete, CancellationToken ct)
        {
            var dto = new FiliereApiDto(Guid.NewGuid(), requete.Nom, requete.TypeFiliereId);
            Filieres.Add(dto);
            return Task.FromResult(dto.Id);
        }
    }

    private sealed class FakeTypeFraisRepository : ITypeFraisRepository
    {
        public Task<IReadOnlyList<TypeFraisApiDto>> ObtenirTypesFraisAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<TypeFraisApiDto>>([new TypeFraisApiDto(IdTypeFrais, "Scolarité", null, true, true, null, true, null)]);
        public Task<Guid> CreerTypeFraisAsync(CreerTypeFraisApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakePeriodeFraisRepository : IPeriodeFraisRepository
    {
        public Task<IReadOnlyList<PeriodeFraisApiDto>> ObtenirPeriodesFraisAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<PeriodeFraisApiDto>>([new PeriodeFraisApiDto(IdPeriodeFrais, "ANNUEL", "Annuel", true, null)]);
        public Task<Guid> CreerPeriodeFraisAsync(CreerPeriodeFraisApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeGrilleTarifaireRepository : IGrilleTarifaireRepository
    {
        public List<GrilleTarifaireApiDto> Grilles { get; } = [];

        public Task<IReadOnlyList<GrilleTarifaireApiDto>> ObtenirGrillesTarifairesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<GrilleTarifaireApiDto>>(Grilles.ToList());

        public Task<Guid> CreerGrilleTarifaireAsync(CreerGrilleTarifaireApiRequest requete, CancellationToken ct)
        {
            var dto = new GrilleTarifaireApiDto(Guid.NewGuid(), requete.TypeFraisId, "Scolarité", requete.PeriodeFraisId, "Annuel", requete.Secteur, requete.TypeEnseignement, requete.Montant);
            Grilles.Add(dto);
            return Task.FromResult(dto.Id);
        }
    }

    private static (ParametresViewModel vm, FakeEtablissementRepository etab, FakeTypeEnseignementRepository typesEns,
        FakeTypeFiliereRepository typesFil, FakeFiliereRepository filieres, FakeGrilleTarifaireRepository grilles) CreerViewModel()
    {
        var etab = new FakeEtablissementRepository();
        var typesEns = new FakeTypeEnseignementRepository();
        var typesFil = new FakeTypeFiliereRepository();
        var filieres = new FakeFiliereRepository();
        var grilles = new FakeGrilleTarifaireRepository();

        var vm = new ParametresViewModel(
            etab, typesEns, typesFil, filieres, new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), grilles);

        return (vm, etab, typesEns, typesFil, filieres, grilles);
    }

    private static async Task AttendreAsync(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++) await Task.Delay(10);
    }

    [Fact]
    public async Task Constructeur_charge_lidentite_reelle_et_le_secteur_en_lecture_seule()
    {
        var (vm, _, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => vm.NomEtablissement.Length > 0);

        Assert.Equal("Complexe Scolaire Le Sahel", vm.NomEtablissement);
        Assert.Equal("AG-2026-001", vm.NumeroAgrement);
        Assert.False(vm.SecteurEstPublic);
        Assert.Equal("Privé", vm.SecteurLibelle);
    }

    [Fact]
    public async Task EnregistrerIdentiteAsync_transmet_les_champs_modifies()
    {
        var (vm, etab, _, _, _, _) = CreerViewModel();
        await AttendreAsync(() => vm.NomEtablissement.Length > 0);

        vm.NomEtablissement = "CS Le Sahel — Site Niamey";
        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);

        Assert.NotNull(etab.DerniereModification);
        Assert.Equal("CS Le Sahel — Site Niamey", etab.DerniereModification!.Nom);
        Assert.Equal("AG-2026-001", etab.DerniereModification.NumeroAgrement);
        Assert.Equal("Identité enregistrée.", vm.MessageIdentite);
    }

    [Fact]
    public async Task ActiverTypeGeneral_active_reellement_puis_devient_non_reactivable()
    {
        var (vm, _, typesEns, _, _, _) = CreerViewModel();
        await AttendreAsync(() => true);

        await vm.ActiverTypeGeneralCommand.ExecuteAsync(null);

        Assert.True(vm.TypeGeneralActif);
        Assert.Null(vm.ErreurTypeEnseignement);

        // Deuxième appel : no-op côté ViewModel (garde locale), le repo réel
        // (EtablissementTypeEnseignementActif) refuserait de toute façon un
        // doublon — cohérent avec ActiverCycleHandler côté serveur.
        typesEns.EchouerActivation = true;
        await vm.ActiverTypeGeneralCommand.ExecuteAsync(null);
        Assert.Null(vm.ErreurTypeEnseignement);
    }

    [Fact]
    public async Task AjouterFiliereAsync_refuse_si_aucun_type_de_filiere_nexiste()
    {
        var (vm, _, _, _, filieres, _) = CreerViewModel();
        await AttendreAsync(() => true);
        vm.NouvelleFiliereNom = "Électricité";

        await vm.AjouterFiliereCommand.ExecuteAsync(null);

        Assert.Equal("Ajoutez d'abord un type de filière.", vm.ErreurFiliere);
        Assert.Empty(filieres.Filieres);
    }

    [Fact]
    public async Task AjouterTypeFiliere_puis_AjouterFiliere_reussissent()
    {
        var (vm, _, _, typesFil, filieres, _) = CreerViewModel();
        await AttendreAsync(() => true);

        vm.NouveauTypeFiliereCode = "CFPT";
        vm.NouveauTypeFiliereNom = "Formation professionnelle courte";
        await vm.AjouterTypeFiliereCommand.ExecuteAsync(null);

        Assert.Single(vm.TypesFilieres);
        Assert.NotNull(vm.TypeFiliereSelectionne);

        vm.NouvelleFiliereNom = "Électricité";
        await vm.AjouterFiliereCommand.ExecuteAsync(null);

        Assert.Single(filieres.Filieres);
        Assert.Equal("Électricité", filieres.Filieres[0].Nom);
        Assert.Null(vm.ErreurFiliere);
    }

    [Fact]
    public async Task AjouterGrilleTarifaireAsync_refuse_un_montant_non_positif()
    {
        var (vm, _, _, _, _, grilles) = CreerViewModel();
        await AttendreAsync(() => vm.TypesFraisDisponibles.Count > 0 && vm.PeriodesFraisDisponibles.Count > 0);
        vm.NouvelleGrilleMontant = 0;

        await vm.AjouterGrilleTarifaireCommand.ExecuteAsync(null);

        Assert.Equal("Le montant doit être strictement positif.", vm.ErreurGrilleTarifaire);
        Assert.Empty(grilles.Grilles);
    }

    [Fact]
    public async Task AjouterGrilleTarifaireAsync_reussit_et_projette_la_ligne_affichee()
    {
        var (vm, _, _, _, _, grilles) = CreerViewModel();
        await AttendreAsync(() => vm.TypesFraisDisponibles.Count > 0 && vm.PeriodesFraisDisponibles.Count > 0);
        vm.NouvelleGrilleMontant = 25000m;

        await vm.AjouterGrilleTarifaireCommand.ExecuteAsync(null);

        Assert.Single(grilles.Grilles);
        Assert.Single(vm.GrillesTarifaires);
        var ligne = vm.GrillesTarifaires[0];
        Assert.Contains("Scolarité", ligne.Nom);
        Assert.Contains("Annuel", ligne.Nom);
        Assert.Equal("Public", ligne.Secteur);
        Assert.Equal(["Général"], ligne.TypesEnseignement);
        Assert.Null(vm.ErreurGrilleTarifaire);
    }
}
