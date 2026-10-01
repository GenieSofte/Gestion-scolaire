using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la modale "Assigner des frais" (2026-09-20) : crée un échéancier
/// réel, avec création à la volée du type de frais et/ou de la période si
/// aucun n'existe encore — sans quoi une installation neuve (zéro type de
/// frais, zéro période) serait une impasse.
/// </summary>
public class AssignerFraisViewModelTests
{
    private static readonly Guid IdEleve = Guid.NewGuid();

    private sealed class FakeTypeFraisRepository : ITypeFraisRepository
    {
        public List<CreerTypeFraisApiRequest> Creations { get; } = [];
        public Task<IReadOnlyList<TypeFraisApiDto>> ObtenirTypesFraisAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<TypeFraisApiDto>>([]);
        public Task<Guid> CreerTypeFraisAsync(CreerTypeFraisApiRequest requete, CancellationToken ct)
        {
            Creations.Add(requete);
            return Task.FromResult(Guid.NewGuid());
        }
    }

    private sealed class FakePeriodeFraisRepository : IPeriodeFraisRepository
    {
        public List<CreerPeriodeFraisApiRequest> Creations { get; } = [];
        public Task<IReadOnlyList<PeriodeFraisApiDto>> ObtenirPeriodesFraisAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<PeriodeFraisApiDto>>([]);
        public Task<Guid> CreerPeriodeFraisAsync(CreerPeriodeFraisApiRequest requete, CancellationToken ct)
        {
            Creations.Add(requete);
            return Task.FromResult(Guid.NewGuid());
        }
    }

    private sealed class FakeEcheancierRepository : IEcheancierRepository
    {
        public CreerEcheancierApiRequest? DernierEcheancier { get; private set; }
        public Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EcheancierApiDto>>([]);
        public Task<Guid> CreerEcheancierAsync(CreerEcheancierApiRequest requete, CancellationToken ct)
        {
            DernierEcheancier = requete;
            return Task.FromResult(Guid.NewGuid());
        }
    }

    private static readonly EleveApiDto Eleve = new(IdEleve, "NE-0001", "Aïcha", "Moussa", Guid.NewGuid(), true);

    [Fact]
    public async Task AjouterTypeAsync_cree_le_type_et_le_selectionne()
    {
        var types = new FakeTypeFraisRepository();
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [], [], types, new FakePeriodeFraisRepository(), new FakeEcheancierRepository());

        vm.NouveauTypeNom = "Cantine";
        await vm.AjouterTypeCommand.ExecuteAsync(null);

        Assert.Single(types.Creations);
        Assert.Equal("Cantine", types.Creations[0].Nom);
        Assert.NotNull(vm.TypeSelectionne);
        Assert.Equal("Cantine", vm.TypeSelectionne!.Nom);
        Assert.Contains(vm.TypeSelectionne, vm.TypesDisponibles);
    }

    [Fact]
    public async Task AjouterPeriodeAsync_derive_un_code_et_cree_la_periode()
    {
        var periodes = new FakePeriodeFraisRepository();
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [], [], new FakeTypeFraisRepository(), periodes, new FakeEcheancierRepository());

        vm.NouvellePeriodeLibelle = "Trimestre 1";
        await vm.AjouterPeriodeCommand.ExecuteAsync(null);

        Assert.Single(periodes.Creations);
        Assert.Equal("TRIMESTRE_1", periodes.Creations[0].Code);
        Assert.Equal("Trimestre 1", vm.PeriodeSelectionnee!.Libelle);
    }

    [Fact]
    public void ConstructeurSansEleveInitial_neSelectionneAucunEleveMaisListeLesDisponibles()
    {
        // Reproduit le correctif réel (2026-09-30) : "Assigner des frais" n'était
        // ouvrable qu'avec un élève déjà préselectionné (menu "…" d'une ligne
        // existante) — un élève sans aucun échéancier n'avait encore aucune
        // ligne, donc aucun moyen d'atteindre cette modale pour la toute
        // première fois. Le bouton global l'ouvre désormais avec eleveInitial
        // = null : l'utilisateur doit choisir l'élève dans la modale elle-même.
        var autreEleve = new EleveApiDto(Guid.NewGuid(), "NE-0002", "Boubacar", "Sani", Guid.NewGuid(), true);
        var vm = new AssignerFraisViewModel(
            null, [Eleve, autreEleve], [], [], [], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), new FakeEcheancierRepository());

        Assert.Null(vm.EleveSelectionne);
        Assert.Equal(2, vm.ElevesDisponibles.Count);
        Assert.Contains(Eleve, vm.ElevesDisponibles);
        Assert.Contains(autreEleve, vm.ElevesDisponibles);
    }

    [Fact]
    public async Task AssignerAsync_refuse_sans_eleve_selectionne()
    {
        var echeanciers = new FakeEcheancierRepository();
        var vm = new AssignerFraisViewModel(
            null, [Eleve], [], [], [], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), echeanciers);

        await vm.AssignerCommand.ExecuteAsync(null);

        Assert.Equal("Sélectionnez un élève.", vm.ErreurEleve);
        Assert.Null(echeanciers.DernierEcheancier);
    }

    [Fact]
    public async Task AssignerAsync_refuse_sans_montant()
    {
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var periode = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var echeanciers = new FakeEcheancierRepository();
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [type], [periode], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), echeanciers);

        await vm.AssignerCommand.ExecuteAsync(null);

        Assert.NotNull(vm.ErreurMontant);
        Assert.Null(echeanciers.DernierEcheancier);
    }

    [Fact]
    public async Task AssignerAsync_cree_lecheancier_avec_les_bonnes_valeurs()
    {
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var periode = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var echeanciers = new FakeEcheancierRepository();
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [type], [periode], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), echeanciers)
        {
            Montant = 60000m,
        };

        await vm.AssignerCommand.ExecuteAsync(null);

        Assert.NotNull(echeanciers.DernierEcheancier);
        Assert.Equal(IdEleve, echeanciers.DernierEcheancier!.EleveId);
        Assert.Equal(type.Id, echeanciers.DernierEcheancier.TypeFraisId);
        Assert.Equal(periode.Id, echeanciers.DernierEcheancier.PeriodeFraisId);
        Assert.Equal(60000m, echeanciers.DernierEcheancier.MontantTotal);
    }

    /// <summary>Garde-fou non bloquant (2026-10-01, question de l'utilisateur
    /// après avoir remarqué qu'on peut assigner des frais à un élève jamais
    /// inscrit) : un échéancier reste légitime sans inscription (acompte de
    /// préinscription, solde d'une année précédente), donc ceci avertit sans
    /// empêcher l'action.</summary>
    [Fact]
    public void ChangerEleve_vers_un_eleve_sans_aucune_inscription_affiche_un_avertissement_non_bloquant()
    {
        var inscription = new InscriptionApiDto(Guid.NewGuid(), IdEleve, Guid.NewGuid(), Guid.NewGuid(), TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive);
        var autreEleve = new EleveApiDto(Guid.NewGuid(), "NE-0002", "Boubacar", "Sani", Guid.NewGuid(), true);
        var vm = new AssignerFraisViewModel(
            null, [Eleve, autreEleve], [inscription], [], [], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), new FakeEcheancierRepository());

        vm.EleveSelectionne = autreEleve;
        Assert.Equal("Cet élève n'a aucune inscription enregistrée — vérifiez qu'il s'agit bien de l'élève concerné avant de continuer.", vm.AvertissementEleveNonInscrit);

        vm.EleveSelectionne = Eleve;
        Assert.Null(vm.AvertissementEleveNonInscrit);
    }

    [Fact]
    public async Task AssignerAsync_nest_pas_bloque_par_lavertissement_de_non_inscription()
    {
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var periode = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var echeanciers = new FakeEcheancierRepository();
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [type], [periode], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), echeanciers)
        {
            Montant = 60000m,
        };

        Assert.NotNull(vm.AvertissementEleveNonInscrit);
        await vm.AssignerCommand.ExecuteAsync(null);

        Assert.NotNull(echeanciers.DernierEcheancier);
        Assert.Equal(IdEleve, echeanciers.DernierEcheancier!.EleveId);
    }
}
