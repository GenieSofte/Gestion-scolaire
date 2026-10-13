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
        public List<TypeFraisApiDto> TypesExistants { get; } = [new TypeFraisApiDto(IdTypeFrais, "Scolarité", null, true, true, null, true, null)];

        public Task<IReadOnlyList<TypeFraisApiDto>> ObtenirTypesFraisAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<TypeFraisApiDto>>(TypesExistants.ToList());

        public Task<Guid> CreerTypeFraisAsync(CreerTypeFraisApiRequest requete, CancellationToken ct)
        {
            var id = Guid.NewGuid();
            TypesExistants.Add(new TypeFraisApiDto(id, requete.Nom, requete.Code, requete.Obligatoire, requete.Recurrent, requete.MontantDefaut, false, null));
            return Task.FromResult(id);
        }

        public Task ArchiverTypeFraisAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakePeriodeFraisRepository : IPeriodeFraisRepository
    {
        public List<PeriodeFraisApiDto> PeriodesExistantes { get; } = [new PeriodeFraisApiDto(IdPeriodeFrais, "ANNUEL", "Annuel", true, null)];

        public Task<IReadOnlyList<PeriodeFraisApiDto>> ObtenirPeriodesFraisAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<PeriodeFraisApiDto>>(PeriodesExistantes.ToList());

        public Task<Guid> CreerPeriodeFraisAsync(CreerPeriodeFraisApiRequest requete, CancellationToken ct)
        {
            var id = Guid.NewGuid();
            PeriodesExistantes.Add(new PeriodeFraisApiDto(id, requete.Code, requete.Libelle, false, null));
            return Task.FromResult(id);
        }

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

    private static (ParametresFraisViewModel vm, FakeTypeFraisRepository types, FakePeriodeFraisRepository periodes, FakeGrilleTarifaireRepository grilles) CreerViewModel()
    {
        var types = new FakeTypeFraisRepository();
        var periodes = new FakePeriodeFraisRepository();
        var grilles = new FakeGrilleTarifaireRepository();
        var vm = new ParametresFraisViewModel(types, periodes, grilles, new FakeNiveauClasseRepository());
        return (vm, types, periodes, grilles);
    }

    private static async Task AttendreAsync(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++) await Task.Delay(10);
    }

    [Fact]
    public async Task AjouterGrilleTarifaireAsync_refuse_un_montant_non_positif()
    {
        var (vm, _, _, grilles) = CreerViewModel();
        await AttendreAsync(() => vm.TypesFraisDisponibles.Count > 0 && vm.PeriodesFraisDisponibles.Count > 0);
        vm.NouvelleGrilleMontant = 0;

        await vm.AjouterGrilleTarifaireCommand.ExecuteAsync(null);

        Assert.Equal("Le montant doit être strictement positif.", vm.NouvelleGrilleMontantErreur);
        Assert.Empty(grilles.Grilles);
    }

    [Fact]
    public async Task AjouterGrilleTarifaireAsync_reussit_et_projette_la_ligne_affichee()
    {
        var (vm, _, _, grilles) = CreerViewModel();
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
        var (vm, _, _, grilles) = CreerViewModel();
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
        var (vm, _, _, grilles) = CreerViewModel();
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

    // ---------- Création à la volée d'un type de frais / d'une période (2026-10-12) ----------

    [Fact]
    public async Task AjouterTypeFraisAsync_refuse_un_nom_vide()
    {
        var (vm, types, _, _) = CreerViewModel();
        await AttendreAsync(() => vm.TypesFraisDisponibles.Count > 0);
        vm.NouveauTypeNom = "   ";

        await vm.AjouterTypeFraisCommand.ExecuteAsync(null);

        Assert.Equal("Entrez un nom avant d'ajouter.", vm.ErreurNouveauType);
        Assert.Single(types.TypesExistants);
    }

    [Fact]
    public async Task AjouterTypeFraisAsync_refuse_un_doublon_insensible_a_la_casse_et_aux_espaces()
    {
        var (vm, types, _, _) = CreerViewModel();
        await AttendreAsync(() => vm.TypesFraisDisponibles.Count > 0);
        vm.NouveauTypeNom = "  scolarité  ";

        await vm.AjouterTypeFraisCommand.ExecuteAsync(null);

        Assert.Equal("Un type de frais nommé « scolarité » existe déjà — sélectionnez-le dans la liste.", vm.ErreurNouveauType);
        Assert.Single(types.TypesExistants);
    }

    [Fact]
    public async Task AjouterTypeFraisAsync_reussit_lajoute_a_la_liste_et_le_selectionne()
    {
        var (vm, types, _, _) = CreerViewModel();
        await AttendreAsync(() => vm.TypesFraisDisponibles.Count > 0);
        vm.NouveauTypeNom = "Transport";

        await vm.AjouterTypeFraisCommand.ExecuteAsync(null);

        Assert.Null(vm.ErreurNouveauType);
        Assert.Equal("Type de frais « Transport » ajouté.", vm.MessageAjoutType);
        Assert.Equal(string.Empty, vm.NouveauTypeNom);
        Assert.False(vm.EstEnCoursAjoutType);
        Assert.Equal(2, types.TypesExistants.Count);
        Assert.Contains(vm.TypesFraisDisponibles, t => t.Nom == "Transport");
        Assert.Equal("Transport", vm.TypeFraisSelectionne?.Nom);
    }

    [Fact]
    public async Task AjouterPeriodeFraisAsync_refuse_un_nom_vide()
    {
        var (vm, _, periodes, _) = CreerViewModel();
        await AttendreAsync(() => vm.PeriodesFraisDisponibles.Count > 0);
        vm.NouvellePeriodeLibelle = "   ";

        await vm.AjouterPeriodeFraisCommand.ExecuteAsync(null);

        Assert.Equal("Entrez un nom avant d'ajouter.", vm.ErreurNouvellePeriode);
        Assert.Single(periodes.PeriodesExistantes);
    }

    [Fact]
    public async Task AjouterPeriodeFraisAsync_refuse_un_doublon_insensible_a_la_casse_et_aux_espaces()
    {
        var (vm, _, periodes, _) = CreerViewModel();
        await AttendreAsync(() => vm.PeriodesFraisDisponibles.Count > 0);
        vm.NouvellePeriodeLibelle = "  annuel  ";

        await vm.AjouterPeriodeFraisCommand.ExecuteAsync(null);

        Assert.Equal("Une période nommée « annuel » existe déjà — sélectionnez-la dans la liste.", vm.ErreurNouvellePeriode);
        Assert.Single(periodes.PeriodesExistantes);
    }

    [Fact]
    public async Task AjouterPeriodeFraisAsync_reussit_lajoute_a_la_liste_et_la_selectionne()
    {
        var (vm, _, periodes, _) = CreerViewModel();
        await AttendreAsync(() => vm.PeriodesFraisDisponibles.Count > 0);
        vm.NouvellePeriodeLibelle = "Trimestre 1";

        await vm.AjouterPeriodeFraisCommand.ExecuteAsync(null);

        Assert.Null(vm.ErreurNouvellePeriode);
        Assert.Equal("Période « Trimestre 1 » ajoutée.", vm.MessageAjoutPeriode);
        Assert.Equal(string.Empty, vm.NouvellePeriodeLibelle);
        Assert.False(vm.EstEnCoursAjoutPeriode);
        Assert.Equal(2, periodes.PeriodesExistantes.Count);
        Assert.Contains(vm.PeriodesFraisDisponibles, p => p.Libelle == "Trimestre 1");
        Assert.Equal("Trimestre 1", vm.PeriodeFraisSelectionnee?.Libelle);
        Assert.Equal("TRIMESTRE_1", periodes.PeriodesExistantes.Last().Code);
    }
}
