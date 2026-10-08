using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre ParametresFraisViewModel, extrait de ParametresViewModel le
/// 2026-09-28 (découpage progressif, voir RAPPORT.md) — mêmes cas que
/// l'ancien ParametresViewModelTests, ViewModel testé directement plutôt
/// qu'à travers la coquille.
/// </summary>
public class ParametresFraisViewModelTests
{
    private static readonly Guid IdTypeFrais = Guid.NewGuid();
    private static readonly Guid IdPeriodeFrais = Guid.NewGuid();

    private sealed class FakeTypeFraisRepository : ITypeFraisRepository
    {
        public Task<IReadOnlyList<TypeFraisApiDto>> ObtenirTypesFraisAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<TypeFraisApiDto>>([new TypeFraisApiDto(IdTypeFrais, "Scolarité", null, true, true, null, true, null)]);
        public Task<Guid> CreerTypeFraisAsync(CreerTypeFraisApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverTypeFraisAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakePeriodeFraisRepository : IPeriodeFraisRepository
    {
        public Task<IReadOnlyList<PeriodeFraisApiDto>> ObtenirPeriodesFraisAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<PeriodeFraisApiDto>>([new PeriodeFraisApiDto(IdPeriodeFrais, "ANNUEL", "Annuel", true, null)]);
        public Task<Guid> CreerPeriodeFraisAsync(CreerPeriodeFraisApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverPeriodeFraisAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeGrilleTarifaireRepository : IGrilleTarifaireRepository
    {
        public List<GrilleTarifaireApiDto> Grilles { get; } = [];

        /// <summary>Simule le refus de ServiceGrillesTarifairesLocal pour un
        /// doublon (type de frais + période + secteur + type d'enseignement
        /// + niveau) — DomainException, jamais AppelApiEchoueException.</summary>
        public bool DoitRefuserCommeDoublon { get; set; }

        public Task<IReadOnlyList<GrilleTarifaireApiDto>> ObtenirGrillesTarifairesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<GrilleTarifaireApiDto>>(Grilles.ToList());

        public Task<Guid> CreerGrilleTarifaireAsync(CreerGrilleTarifaireApiRequest requete, CancellationToken ct)
        {
            if (DoitRefuserCommeDoublon)
                throw new GenieSoft.Domain.Exceptions.DomainException("Une grille tarifaire existe déjà pour cette combinaison de type de frais, période, secteur, type d'enseignement et niveau.");

            var dto = new GrilleTarifaireApiDto(
                Guid.NewGuid(), requete.TypeFraisId, "Scolarité", requete.PeriodeFraisId, "Annuel", requete.Secteur, requete.TypeEnseignement,
                requete.Montant, requete.NiveauClasseId, requete.NiveauClasseId is not null ? "Terminale" : null);
            Grilles.Add(dto);
            return Task.FromResult(dto.Id);
        }

        public Task ModifierGrilleTarifaireAsync(Guid grilleTarifaireId, ModifierGrilleTarifaireApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();

        public Task ArchiverGrilleTarifaireAsync(Guid grilleTarifaireId, CancellationToken ct)
            => throw new NotSupportedException();

        public Task<decimal?> ResoudreMontantSuggereAsync(Guid typeFraisId, Guid periodeFraisId, Guid classeId, CancellationToken ct)
            => throw new NotSupportedException();
    }

    private sealed class FakeNiveauClasseRepository : INiveauClasseRepository
    {
        public List<NiveauClasseApiDto> Niveaux { get; } = [];

        public Task<IReadOnlyList<NiveauClasseApiDto>> ObtenirNiveauxClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<NiveauClasseApiDto>>(Niveaux.ToList());
        public Task<Guid> CreerNiveauClasseAsync(CreerNiveauClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierNiveauClasseAsync(Guid niveauClasseId, ModifierNiveauClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverNiveauClasseAsync(Guid niveauClasseId, CancellationToken ct) => throw new NotSupportedException();
    }

    private static (ParametresFraisViewModel vm, FakeGrilleTarifaireRepository grilles) CreerViewModel()
    {
        var grilles = new FakeGrilleTarifaireRepository();
        var vm = new ParametresFraisViewModel(new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), grilles, new FakeNiveauClasseRepository());
        return (vm, grilles);
    }

    private static async Task AttendreAsync(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++) await Task.Delay(10);
    }

    [Fact]
    public async Task AjouterGrilleTarifaireAsync_refuse_un_montant_non_positif()
    {
        var (vm, grilles) = CreerViewModel();
        await AttendreAsync(() => vm.TypesFraisDisponibles.Count > 0 && vm.PeriodesFraisDisponibles.Count > 0);
        vm.NouvelleGrilleMontant = 0;

        await vm.AjouterGrilleTarifaireCommand.ExecuteAsync(null);

        Assert.Equal("Le montant doit être strictement positif.", vm.NouvelleGrilleMontantErreur);
        Assert.Empty(grilles.Grilles);
    }

    [Fact]
    public async Task AjouterGrilleTarifaireAsync_reussit_et_projette_la_ligne_affichee()
    {
        var (vm, grilles) = CreerViewModel();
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
        Assert.Null(ligne.NiveauNom);
        Assert.Null(vm.ErreurGrilleTarifaire);
        Assert.Equal("Grille tarifaire ajoutée avec succès.", vm.MessageSuccesGrilleTarifaire);
    }

    /// <summary>Tarification par niveau (2026-10-08, RAPPORT.md §74, retour utilisateur :
    /// les établissements privés tarifient réellement par niveau de classe).</summary>
    [Fact]
    public async Task AjouterGrilleTarifaireAsync_transmet_le_niveau_de_classe_selectionne()
    {
        var niveau = new NiveauClasseApiDto(Guid.NewGuid(), "Terminale", CycleApi.Lycee);
        var (vm, grilles) = CreerViewModel();
        await AttendreAsync(() => vm.TypesFraisDisponibles.Count > 0 && vm.PeriodesFraisDisponibles.Count > 0);
        vm.NouvelleGrilleMontant = 150000m;
        vm.NouvelleGrilleNiveauSelectionne = niveau;

        await vm.AjouterGrilleTarifaireCommand.ExecuteAsync(null);

        Assert.Single(grilles.Grilles);
        Assert.Equal(niveau.Id, grilles.Grilles[0].NiveauClasseId);
        var ligne = Assert.Single(vm.GrillesTarifaires);
        Assert.Equal("Terminale", ligne.NiveauNom);
    }

    /// <summary>Corrige un trou trouvé en balayant le projet pour le même
    /// bug que "coefficient en double" (2026-10-01, MatieresFicheViewModel) :
    /// ServiceGrillesTarifairesLocal.CreerGrilleTarifaireAsync lève
    /// DomainException pour un doublon, jamais AppelApiEchoueException —
    /// le catch manquait ici aussi.</summary>
    [Fact]
    public async Task AjouterGrilleTarifaireAsync_affiche_un_message_clair_sur_un_doublon_au_lieu_de_planter()
    {
        var (vm, grilles) = CreerViewModel();
        await AttendreAsync(() => vm.TypesFraisDisponibles.Count > 0 && vm.PeriodesFraisDisponibles.Count > 0);
        grilles.DoitRefuserCommeDoublon = true;
        vm.NouvelleGrilleMontant = 25000m;

        await vm.AjouterGrilleTarifaireCommand.ExecuteAsync(null);

        Assert.Equal(
            "Une grille tarifaire existe déjà pour cette combinaison de type de frais, période, secteur, type d'enseignement et niveau.",
            vm.ErreurGrilleTarifaire);
        Assert.False(vm.EstEnCoursAjoutGrilleTarifaire);
        Assert.Empty(grilles.Grilles);
        Assert.Equal(25000m, vm.NouvelleGrilleMontant);
    }
}
