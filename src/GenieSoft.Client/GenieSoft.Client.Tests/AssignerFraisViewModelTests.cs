using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la modale "Assigner des frais" (2026-09-20) : crée un échéancier
/// réel, avec création à la volée du type de frais et/ou de la période si
/// aucun n'existe encore. Étendue le 2026-10-06 (audit équipe
/// pluridisciplinaire dédié) : recherche d'élève (voir AssignerFraisView,
/// hors périmètre de ces tests ViewModel-only), rejet des doublons de nom
/// (type/période), archivage d'un type/période créé par erreur,
/// DomainException catchée sur les 3 actions réseau, garde-fou de
/// concurrence sur "Assigner" pendant un "Ajouter" en cours.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class AssignerFraisViewModelTests
{
    private static readonly Guid IdEleve = Guid.NewGuid();

    private sealed class FakeTypeFraisRepository : ITypeFraisRepository
    {
        public List<CreerTypeFraisApiRequest> Creations { get; } = [];
        public Guid? DernierIdArchive { get; private set; }
        public Exception? EchecCreation { get; set; }
        public Exception? EchecArchivage { get; set; }

        public Task<IReadOnlyList<TypeFraisApiDto>> ObtenirTypesFraisAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<TypeFraisApiDto>>([]);

        public Task<Guid> CreerTypeFraisAsync(CreerTypeFraisApiRequest requete, CancellationToken ct)
        {
            if (EchecCreation is { } ex) return Task.FromException<Guid>(ex);
            Creations.Add(requete);
            return Task.FromResult(Guid.NewGuid());
        }

        public Task ArchiverTypeFraisAsync(Guid id, CancellationToken ct)
        {
            if (EchecArchivage is { } ex) return Task.FromException(ex);
            DernierIdArchive = id;
            return Task.CompletedTask;
        }
        public Task RenommerTypeFraisAsync(Guid id, string nom, CancellationToken ct) => throw new NotSupportedException();
        public Task RestaurerTypeFraisAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public Task DefinirRecurrenceTypeFraisAsync(Guid id, bool recurrent, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakePeriodeFraisRepository : IPeriodeFraisRepository
    {
        public List<CreerPeriodeFraisApiRequest> Creations { get; } = [];
        public Guid? DernierIdArchive { get; private set; }
        public Exception? EchecCreation { get; set; }

        public Task<IReadOnlyList<PeriodeFraisApiDto>> ObtenirPeriodesFraisAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<PeriodeFraisApiDto>>([]);

        public Task<Guid> CreerPeriodeFraisAsync(CreerPeriodeFraisApiRequest requete, CancellationToken ct)
        {
            if (EchecCreation is { } ex) return Task.FromException<Guid>(ex);
            Creations.Add(requete);
            return Task.FromResult(Guid.NewGuid());
        }

        public Task ArchiverPeriodeFraisAsync(Guid id, CancellationToken ct)
        {
            DernierIdArchive = id;
            return Task.CompletedTask;
        }
        public Task RenommerPeriodeFraisAsync(Guid id, string libelle, CancellationToken ct) => throw new NotSupportedException();
        public Task RestaurerPeriodeFraisAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEcheancierRepository : IEcheancierRepository
    {
        public CreerEcheancierApiRequest? DernierEcheancier { get; private set; }
        public CreerEcheanciersApiRequest? DernierLot { get; private set; }
        public Exception? Echec { get; set; }
        public Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EcheancierApiDto>>([]);

        public Task<Guid> CreerEcheancierAsync(CreerEcheancierApiRequest requete, CancellationToken ct)
        {
            if (Echec is { } ex) return Task.FromException<Guid>(ex);
            DernierEcheancier = requete;
            return Task.FromResult(Guid.NewGuid());
        }

        public Task<IReadOnlyList<Guid>> CreerEcheanciersAsync(CreerEcheanciersApiRequest requete, CancellationToken ct)
        {
            if (Echec is { } ex) return Task.FromException<IReadOnlyList<Guid>>(ex);
            DernierLot = requete;
            return Task.FromResult<IReadOnlyList<Guid>>(requete.Periodes.Select(_ => Guid.NewGuid()).ToList());
        }

        public Task ModifierEcheancierAsync(Guid id, ModifierEcheancierApiRequest requete, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task<IReadOnlyList<AssignationEleveApiDto>> ObtenirAssignationsParEleveAsync(CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    /// <summary>RAPPORT.md §74 : résout un montant suggéré pour la suggestion automatique
    /// (SuggererMontantAsync) — par défaut aucune grille configurée (renvoie null), les tests
    /// qui veulent une suggestion positionnent <see cref="MontantSuggere"/>.</summary>
    private sealed class FakeGrilleTarifaireRepository : IGrilleTarifaireRepository
    {
        public decimal? MontantSuggere { get; set; }

        /// <summary>Tarif propre à une période : l'emporte sur <see cref="MontantSuggere"/>, null voulant dire « aucun tarif ».</summary>
        public Dictionary<Guid, decimal?> ParPeriode { get; } = [];

        public Task<IReadOnlyList<GrilleTarifaireApiDto>> ObtenirGrillesTarifairesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<GrilleTarifaireApiDto>>([]);
        public Task<Guid> CreerGrilleTarifaireAsync(CreerGrilleTarifaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierGrilleTarifaireAsync(Guid grilleTarifaireId, ModifierGrilleTarifaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverGrilleTarifaireAsync(Guid grilleTarifaireId, CancellationToken ct) => throw new NotSupportedException();
        public Task<decimal?> ResoudreMontantSuggereAsync(Guid typeFraisId, Guid periodeFraisId, Guid classeId, CancellationToken ct) =>
            Task.FromResult(ParPeriode.TryGetValue(periodeFraisId, out var tarif) ? tarif : MontantSuggere);
    }

    private static readonly EleveApiDto Eleve = new(IdEleve, "NE-0001", "Aïcha", "Moussa", Guid.NewGuid(), true);

    [Fact]
    public async Task AjouterTypeAsync_cree_le_type_et_le_selectionne()
    {
        var types = new FakeTypeFraisRepository();
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [], [], types, new FakePeriodeFraisRepository(), new FakeEcheancierRepository(), new FakeGrilleTarifaireRepository());

        vm.NouveauTypeNom = "Cantine";
        await vm.AjouterTypeCommand.ExecuteAsync(null);

        Assert.Single(types.Creations);
        Assert.Equal("Cantine", types.Creations[0].Nom);
        Assert.NotNull(vm.TypeSelectionne);
        Assert.Equal("Cantine", vm.TypeSelectionne!.Nom);
        Assert.Contains(vm.TypeSelectionne, vm.TypesDisponibles);
        Assert.Equal("Type de frais « Cantine » ajouté.", vm.MessageConfirmationType);
    }

    [Fact]
    public async Task AjouterTypeAsync_refuse_un_nom_deja_dans_la_liste_sans_appeler_le_service()
    {
        var typeExistant = new TypeFraisApiDto(Guid.NewGuid(), "Cantine", null, true, true, null, false, null);
        var types = new FakeTypeFraisRepository();
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [typeExistant], [], types, new FakePeriodeFraisRepository(), new FakeEcheancierRepository(), new FakeGrilleTarifaireRepository());

        vm.NouveauTypeNom = "  cantine  ";
        await vm.AjouterTypeCommand.ExecuteAsync(null);

        Assert.Empty(types.Creations);
        Assert.NotNull(vm.ErreurType);
    }

    [Fact]
    public async Task AjouterTypeAsync_catche_DomainException()
    {
        var types = new FakeTypeFraisRepository { EchecCreation = new DomainException("Un type de frais nommé « Cantine » existe déjà.") };
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [], [], types, new FakePeriodeFraisRepository(), new FakeEcheancierRepository(), new FakeGrilleTarifaireRepository());

        vm.NouveauTypeNom = "Cantine";
        await vm.AjouterTypeCommand.ExecuteAsync(null);

        Assert.Equal("Un type de frais nommé « Cantine » existe déjà.", vm.ErreurType);
    }

    /// <summary>Confirmation désormais INLINE (2026-10-07, correctif) : ArchiverTypeCommand
    /// n'ouvre plus de deuxième modale — ServiceModal n'en autorise qu'une à la fois, ce
    /// qui levait InvalidOperationException dans l'application réelle.</summary>
    [Fact]
    public async Task ArchiverTypeAsync_retire_le_type_de_la_liste_apres_confirmation()
    {
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Cantine", null, true, true, null, false, null);
        var types = new FakeTypeFraisRepository();
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [type], [], types, new FakePeriodeFraisRepository(), new FakeEcheancierRepository(), new FakeGrilleTarifaireRepository());

        vm.ArchiverTypeCommand.Execute(null);
        Assert.True(vm.DemandeConfirmationArchiverType);

        await vm.ConfirmerArchiverTypeCommand.ExecuteAsync(null);

        Assert.Equal(type.Id, types.DernierIdArchive);
        Assert.DoesNotContain(type, vm.TypesDisponibles);
        Assert.Null(vm.TypeSelectionne);
        Assert.False(vm.DemandeConfirmationArchiverType);
    }

    [Fact]
    public void ArchiverTypeCommand_est_desactive_pour_un_type_systeme()
    {
        var typeSysteme = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, Systeme: true, EtablissementId: null);
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [typeSysteme], [], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), new FakeEcheancierRepository(), new FakeGrilleTarifaireRepository());

        Assert.False(vm.ArchiverTypeCommand.CanExecute(null));
    }

    [Fact]
    public async Task ConstructeurExclutLesTypesEtPeriodesArchives()
    {
        var typeActif = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, false, null);
        var typeArchive = new TypeFraisApiDto(Guid.NewGuid(), "Ancien", null, true, true, null, false, null, EstArchive: true);
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [typeActif, typeArchive], [], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), new FakeEcheancierRepository(), new FakeGrilleTarifaireRepository());

        Assert.Single(vm.TypesDisponibles);
        Assert.Equal(typeActif, vm.TypesDisponibles[0]);
        await Task.CompletedTask;
    }

    [Fact]
    public async Task AjouterPeriodeAsync_derive_un_code_et_cree_la_periode()
    {
        var periodes = new FakePeriodeFraisRepository();
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [], [], new FakeTypeFraisRepository(), periodes, new FakeEcheancierRepository(), new FakeGrilleTarifaireRepository());

        vm.NouvellePeriodeLibelle = "Trimestre 1";
        await vm.AjouterPeriodeCommand.ExecuteAsync(null);

        Assert.Single(periodes.Creations);
        Assert.Equal("TRIMESTRE_1", periodes.Creations[0].Code);
        Assert.Equal("Trimestre 1", vm.PeriodeSelectionnee!.Libelle);
        Assert.Equal("Période « Trimestre 1 » ajoutée.", vm.MessageConfirmationPeriode);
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
            null, [Eleve, autreEleve], [], [], [], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), new FakeEcheancierRepository(), new FakeGrilleTarifaireRepository());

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
            null, [Eleve], [], [], [], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), echeanciers, new FakeGrilleTarifaireRepository());

        await vm.AssignerCommand.ExecuteAsync(null);

        Assert.Equal("Sélectionnez un élève.", vm.ErreurEleve);
        Assert.Null(echeanciers.DernierLot);
    }

    [Fact]
    public async Task AssignerAsync_refuse_sans_montant()
    {
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var periode = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var echeanciers = new FakeEcheancierRepository();
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [type], [periode], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), echeanciers, new FakeGrilleTarifaireRepository());
        vm.PeriodesChoix[0].EstCochee = true;

        await vm.AssignerCommand.ExecuteAsync(null);

        Assert.NotNull(vm.ErreurMontant);
        Assert.Null(echeanciers.DernierLot);
    }

    /// <summary>Point 13.1 de l'audit (assignation multi-périodes) : sans aucune case
    /// cochée, "Assigner" doit être refusé, jamais envoyer un lot vide.</summary>
    [Fact]
    public async Task AssignerAsync_refuse_sans_aucune_periode_cochee()
    {
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var periode = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var echeanciers = new FakeEcheancierRepository();
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [type], [periode], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), echeanciers, new FakeGrilleTarifaireRepository())
        {
            Montant = 60000m,
        };

        await vm.AssignerCommand.ExecuteAsync(null);

        Assert.Equal("Cochez au moins une période.", vm.ErreurPeriode);
        Assert.Null(echeanciers.DernierLot);
    }

    [Fact]
    public async Task AssignerAsync_cree_lecheancier_avec_les_bonnes_valeurs()
    {
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var periode = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var echeanciers = new FakeEcheancierRepository();
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [type], [periode], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), echeanciers, new FakeGrilleTarifaireRepository())
        {
            Montant = 60000m,
        };
        vm.PeriodesChoix[0].EstCochee = true;

        await vm.AssignerCommand.ExecuteAsync(null);

        Assert.NotNull(echeanciers.DernierLot);
        Assert.Equal(IdEleve, echeanciers.DernierLot!.EleveId);
        Assert.Equal(type.Id, echeanciers.DernierLot.TypeFraisId);
        Assert.Equal(periode.Id, Assert.Single(echeanciers.DernierLot.Periodes).PeriodeFraisId);
        Assert.Equal(60000m, echeanciers.DernierLot.MontantTotal);
    }

    /// <summary>Point 13.1 de l'audit — plusieurs périodes cochées en une seule action
    /// doivent produire un seul appel transactionnel portant toutes les périodes, pas
    /// un appel par période.</summary>
    [Fact]
    public async Task AssignerAsync_assigne_plusieurs_periodes_en_un_seul_appel()
    {
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var periode1 = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var periode2 = new PeriodeFraisApiDto(Guid.NewGuid(), "T2", "Trimestre 2", true, null);
        var periode3 = new PeriodeFraisApiDto(Guid.NewGuid(), "T3", "Trimestre 3", true, null);
        var echeanciers = new FakeEcheancierRepository();
        var vm = new AssignerFraisViewModel(
            Eleve, [Eleve], [], [type], [periode1, periode2, periode3],
            new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), echeanciers, new FakeGrilleTarifaireRepository())
        {
            Montant = 25000m,
        };
        vm.PeriodesChoix[0].EstCochee = true;
        vm.PeriodesChoix[2].EstCochee = true;

        await vm.AssignerCommand.ExecuteAsync(null);

        Assert.NotNull(echeanciers.DernierLot);
        Assert.Equal(2, echeanciers.DernierLot!.Periodes.Count);
        Assert.Contains(echeanciers.DernierLot.Periodes, p => p.PeriodeFraisId == periode1.Id);
        Assert.Contains(echeanciers.DernierLot.Periodes, p => p.PeriodeFraisId == periode3.Id);
        Assert.DoesNotContain(echeanciers.DernierLot.Periodes, p => p.PeriodeFraisId == periode2.Id);
    }

    /// <summary>Cocher une période sans lui donner d'échéance propre doit laisser
    /// cette échéance à null (jamais obligatoire, voir la maquette de l'audit) — seule
    /// une valeur explicitement saisie par l'utilisateur est transmise.</summary>
    [Fact]
    public async Task AssignerAsync_transmet_lecheance_propre_a_chaque_periode()
    {
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var periode1 = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var periode2 = new PeriodeFraisApiDto(Guid.NewGuid(), "T2", "Trimestre 2", true, null);
        var echeanciers = new FakeEcheancierRepository();
        var vm = new AssignerFraisViewModel(
            Eleve, [Eleve], [], [type], [periode1, periode2],
            new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), echeanciers, new FakeGrilleTarifaireRepository())
        {
            Montant = 25000m,
        };
        vm.PeriodesChoix[0].EstCochee = true;
        vm.PeriodesChoix[0].Echeance = new DateTimeOffset(2026, 10, 15, 0, 0, 0, TimeSpan.Zero);
        vm.PeriodesChoix[1].EstCochee = true;
        vm.PeriodesChoix[1].Echeance = new DateTimeOffset(2027, 1, 15, 0, 0, 0, TimeSpan.Zero);

        await vm.AssignerCommand.ExecuteAsync(null);

        var echeance1 = Assert.Single(echeanciers.DernierLot!.Periodes, p => p.PeriodeFraisId == periode1.Id).Echeance;
        var echeance2 = Assert.Single(echeanciers.DernierLot.Periodes, p => p.PeriodeFraisId == periode2.Id).Echeance;
        Assert.Equal(new DateTime(2026, 10, 15), echeance1!.Value);
        Assert.Equal(new DateTime(2027, 1, 15), echeance2!.Value);
    }

    /// <summary>Second audit du même jour (retour utilisateur direct) : une réduction
    /// (bourse, remise familiale…) cochée avec un montant et un motif valides doit être
    /// transmise avec l'échéancier.</summary>
    [Fact]
    public async Task AssignerAsync_transmet_la_reduction_quand_elle_est_appliquee()
    {
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var periode = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var echeanciers = new FakeEcheancierRepository();
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [type], [periode], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), echeanciers, new FakeGrilleTarifaireRepository())
        {
            Montant = 60000m,
            AppliquerReduction = true,
            MontantReduction = 15000m,
            MotifReduction = "Bourse au mérite",
        };
        vm.PeriodesChoix[0].EstCochee = true;

        await vm.AssignerCommand.ExecuteAsync(null);

        Assert.NotNull(echeanciers.DernierLot);
        Assert.Equal(15000m, echeanciers.DernierLot!.MontantReduction);
        Assert.Equal("Bourse au mérite", echeanciers.DernierLot.MotifReduction);
    }

    [Fact]
    public async Task AssignerAsync_refuse_une_reduction_sans_motif()
    {
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var periode = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var echeanciers = new FakeEcheancierRepository();
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [type], [periode], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), echeanciers, new FakeGrilleTarifaireRepository())
        {
            Montant = 60000m,
            AppliquerReduction = true,
            MontantReduction = 15000m,
        };
        vm.PeriodesChoix[0].EstCochee = true;

        await vm.AssignerCommand.ExecuteAsync(null);

        Assert.NotNull(vm.ErreurReduction);
        Assert.Null(echeanciers.DernierLot);
    }

    [Fact]
    public async Task AssignerAsync_refuse_une_reduction_superieure_au_montant()
    {
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var periode = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var echeanciers = new FakeEcheancierRepository();
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [type], [periode], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), echeanciers, new FakeGrilleTarifaireRepository())
        {
            Montant = 60000m,
            AppliquerReduction = true,
            MontantReduction = 70000m,
            MotifReduction = "Bourse",
        };
        vm.PeriodesChoix[0].EstCochee = true;

        await vm.AssignerCommand.ExecuteAsync(null);

        Assert.NotNull(vm.ErreurReduction);
        Assert.Null(echeanciers.DernierLot);
    }

    /// <summary>Décocher la case doit redonner un formulaire propre (pas de résidu
    /// de saisie envoyé par erreur si l'utilisateur recoche puis valide sans ressaisir).</summary>
    [Fact]
    public void OnAppliquerReductionChanged_decocher_efface_les_champs_de_reduction()
    {
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [], [], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), new FakeEcheancierRepository(), new FakeGrilleTarifaireRepository())
        {
            AppliquerReduction = true,
            MontantReduction = 15000m,
            MotifReduction = "Bourse",
        };

        vm.AppliquerReduction = false;

        Assert.Null(vm.MontantReduction);
        Assert.Equal(string.Empty, vm.MotifReduction);
    }

    [Fact]
    public async Task AssignerAsync_catche_DomainException()
    {
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var periode = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var echeanciers = new FakeEcheancierRepository { Echec = new DomainException("Le montant total ne peut pas dépasser 9 999 999 999,99.") };
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [type], [periode], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), echeanciers, new FakeGrilleTarifaireRepository())
        {
            Montant = 60000m,
        };
        vm.PeriodesChoix[0].EstCochee = true;

        await vm.AssignerCommand.ExecuteAsync(null);

        Assert.Equal("Le montant total ne peut pas dépasser 9 999 999 999,99.", vm.MessageErreur);
    }

    [Fact]
    public async Task AssignerAsync_refuse_un_montant_superieur_a_la_borne_domain()
    {
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var periode = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var echeanciers = new FakeEcheancierRepository();
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [type], [periode], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), echeanciers, new FakeGrilleTarifaireRepository())
        {
            Montant = 10_000_000_000m,
        };
        vm.PeriodesChoix[0].EstCochee = true;

        await vm.AssignerCommand.ExecuteAsync(null);

        Assert.NotNull(vm.ErreurMontant);
        Assert.Null(echeanciers.DernierLot);
    }

    [Fact]
    public void AssignerCommand_est_desactive_pendant_lajout_dun_type_ou_dune_periode()
    {
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [], [], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), new FakeEcheancierRepository(), new FakeGrilleTarifaireRepository());

        vm.EstEnCoursAjoutType = true;
        Assert.False(vm.AssignerCommand.CanExecute(null));

        vm.EstEnCoursAjoutType = false;
        vm.EstEnCoursAjoutPeriode = true;
        Assert.False(vm.AssignerCommand.CanExecute(null));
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
            null, [Eleve, autreEleve], [inscription], [], [], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), new FakeEcheancierRepository(), new FakeGrilleTarifaireRepository());

        vm.EleveSelectionne = autreEleve;
        Assert.Equal("Cet élève n'a aucune inscription enregistrée — vérifiez qu'il s'agit bien de l'élève concerné avant de continuer.", vm.AvertissementEleveNonInscrit);

        vm.EleveSelectionne = Eleve;
        Assert.Null(vm.AvertissementEleveNonInscrit);
    }

    private static async Task AttendreAsync(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++) await Task.Delay(10);
    }

    /// <summary>RAPPORT.md §74 : le montant se pré-remplit automatiquement depuis la grille
    /// tarifaire résolue pour la classe de l'élève — toujours modifiable, jamais bloquant.</summary>
    [Fact]
    public async Task Montant_se_suggere_automatiquement_quand_une_grille_tarifaire_sapplique()
    {
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var periode = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var inscription = new InscriptionApiDto(Guid.NewGuid(), IdEleve, Guid.NewGuid(), Guid.NewGuid(), TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive);
        var grilles = new FakeGrilleTarifaireRepository { MontantSuggere = 150000m };
        var vm = new AssignerFraisViewModel(
            Eleve, [Eleve], [inscription], [type], [periode], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), new FakeEcheancierRepository(), grilles);
        vm.PeriodesChoix[0].EstCochee = true;

        await AttendreAsync(() => vm.Montant is not null);

        Assert.Equal(150000m, vm.Montant);
        Assert.True(vm.MontantEstSuggere);
        Assert.NotNull(vm.TexteAideMontant);
    }

    private static (AssignerFraisViewModel Vm, PeriodeFraisApiDto T1, PeriodeFraisApiDto T2) VmDeuxPeriodes(decimal? tarifT1, decimal? tarifT2)
    {
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var t1 = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var t2 = new PeriodeFraisApiDto(Guid.NewGuid(), "T2", "Trimestre 2", false, null);
        var inscription = new InscriptionApiDto(Guid.NewGuid(), IdEleve, Guid.NewGuid(), Guid.NewGuid(), TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive);
        var grilles = new FakeGrilleTarifaireRepository();
        grilles.ParPeriode[t1.Id] = tarifT1;
        grilles.ParPeriode[t2.Id] = tarifT2;
        var vm = new AssignerFraisViewModel(
            Eleve, [Eleve], [inscription], [type], [t1, t2], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), new FakeEcheancierRepository(), grilles);
        return (vm, t1, t2);
    }

    /// <summary>Signalé le 2026-10-31 : une période sans tarif gardait le montant pré-rempli pour Trimestre 1, enregistré tel quel.</summary>
    [Fact]
    public async Task Passer_a_une_periode_sans_tarif_retire_le_montant_suggere_et_le_dit()
    {
        var (vm, _, _) = VmDeuxPeriodes(150000m, null);
        vm.PeriodesChoix[0].EstCochee = true;
        await AttendreAsync(() => vm.Montant is not null);

        vm.PeriodesChoix[0].EstCochee = false;
        vm.PeriodesChoix[1].EstCochee = true;
        await AttendreAsync(() => vm.AvertissementTarif is not null);

        Assert.Null(vm.Montant);
        Assert.False(vm.MontantEstSuggere);
        Assert.Contains("Aucun tarif", vm.AvertissementTarif);
        Assert.Contains("Trimestre 2", vm.AvertissementTarif);
    }

    [Fact]
    public async Task Cocher_aussi_une_periode_sans_tarif_ne_lui_applique_pas_le_tarif_de_l_autre()
    {
        var (vm, _, _) = VmDeuxPeriodes(150000m, null);
        vm.PeriodesChoix[0].EstCochee = true;
        await AttendreAsync(() => vm.Montant is not null);

        vm.PeriodesChoix[1].EstCochee = true;
        await AttendreAsync(() => vm.AvertissementTarif is not null);

        Assert.Null(vm.Montant);
        Assert.Contains("Trimestre 2", vm.AvertissementTarif);
        Assert.DoesNotContain("Trimestre 1", vm.AvertissementTarif);
    }

    [Fact]
    public async Task Deux_periodes_aux_tarifs_differents_ne_prennent_pas_le_premier_montant()
    {
        var (vm, _, _) = VmDeuxPeriodes(150000m, 90000m);
        vm.PeriodesChoix[0].EstCochee = true;
        await AttendreAsync(() => vm.Montant is not null);

        vm.PeriodesChoix[1].EstCochee = true;
        await AttendreAsync(() => vm.AvertissementTarif is not null);

        Assert.Null(vm.Montant);
        Assert.Contains("pas le même tarif", vm.AvertissementTarif);
    }

    [Fact]
    public async Task Deux_periodes_au_meme_tarif_gardent_la_suggestion_sans_avertissement()
    {
        var (vm, _, _) = VmDeuxPeriodes(150000m, 150000m);
        vm.PeriodesChoix[0].EstCochee = true;
        vm.PeriodesChoix[1].EstCochee = true;
        await AttendreAsync(() => vm.Montant is not null);
        await Task.Delay(50);

        Assert.Equal(150000m, vm.Montant);
        Assert.True(vm.MontantEstSuggere);
        Assert.Null(vm.AvertissementTarif);
    }

    /// <summary>Une saisie à la main reste possible sur une période sans tarif (cas particulier, acompte) et n'est jamais effacée.</summary>
    [Fact]
    public async Task Un_montant_saisi_a_la_main_reste_sur_une_periode_sans_tarif()
    {
        var (vm, _, _) = VmDeuxPeriodes(null, null);
        vm.Montant = 75000m;
        vm.PeriodesChoix[0].EstCochee = true;
        await AttendreAsync(() => vm.AvertissementTarif is not null);

        Assert.Equal(75000m, vm.Montant);
    }

    /// <summary>Une fois modifié à la main, le montant ne doit plus jamais être écrasé par une
    /// suggestion ultérieure (même changer le type/la période ne doit rien écraser).</summary>
    [Fact]
    public async Task Montant_modifie_manuellement_nest_plus_jamais_ecrase_par_une_suggestion()
    {
        var type1 = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var type2 = new TypeFraisApiDto(Guid.NewGuid(), "Cantine", null, true, true, null, true, null);
        var periode = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var inscription = new InscriptionApiDto(Guid.NewGuid(), IdEleve, Guid.NewGuid(), Guid.NewGuid(), TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive);
        var grilles = new FakeGrilleTarifaireRepository { MontantSuggere = 150000m };
        var vm = new AssignerFraisViewModel(
            Eleve, [Eleve], [inscription], [type1, type2], [periode], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), new FakeEcheancierRepository(), grilles);
        vm.PeriodesChoix[0].EstCochee = true;
        await AttendreAsync(() => vm.Montant is not null);

        vm.Montant = 5000m;
        grilles.MontantSuggere = 200000m;
        vm.TypeSelectionne = type2;
        await Task.Delay(20);

        Assert.Equal(5000m, vm.Montant);
        Assert.False(vm.MontantEstSuggere);
    }

    [Fact]
    public async Task AssignerAsync_nest_pas_bloque_par_lavertissement_de_non_inscription()
    {
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var periode = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var echeanciers = new FakeEcheancierRepository();
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [type], [periode], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), echeanciers, new FakeGrilleTarifaireRepository())
        {
            Montant = 60000m,
        };
        vm.PeriodesChoix[0].EstCochee = true;

        Assert.NotNull(vm.AvertissementEleveNonInscrit);
        await vm.AssignerCommand.ExecuteAsync(null);

        Assert.NotNull(echeanciers.DernierLot);
        Assert.Equal(IdEleve, echeanciers.DernierLot!.EleveId);
    }

    /// <summary>Garde-fou non bloquant (2026-10-10, avis de l'utilisateur après avoir
    /// remarqué qu'on peut faire payer un élève plus que ce que définit la grille
    /// tarifaire, sans aucune trace) : saisir un montant supérieur à la grille résolue
    /// pour cette combinaison élève × type × période avertit, sans jamais bloquer.</summary>
    [Fact]
    public async Task Montant_superieur_a_la_grille_resolue_affiche_un_avertissement_non_bloquant()
    {
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var periode = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var inscription = new InscriptionApiDto(Guid.NewGuid(), IdEleve, Guid.NewGuid(), Guid.NewGuid(), TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive);
        var grilles = new FakeGrilleTarifaireRepository { MontantSuggere = 150000m };
        var vm = new AssignerFraisViewModel(
            Eleve, [Eleve], [inscription], [type], [periode], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), new FakeEcheancierRepository(), grilles);
        vm.PeriodesChoix[0].EstCochee = true;
        await AttendreAsync(() => vm.Montant is not null);

        vm.Montant = 500000m;

        Assert.Contains("150 000 FCFA", vm.AvertissementMontantSuperieurGrille);
    }

    [Fact]
    public async Task Montant_egal_ou_inferieur_a_la_grille_resolue_naffiche_aucun_avertissement()
    {
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var periode = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var inscription = new InscriptionApiDto(Guid.NewGuid(), IdEleve, Guid.NewGuid(), Guid.NewGuid(), TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive);
        var grilles = new FakeGrilleTarifaireRepository { MontantSuggere = 150000m };
        var vm = new AssignerFraisViewModel(
            Eleve, [Eleve], [inscription], [type], [periode], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), new FakeEcheancierRepository(), grilles);
        vm.PeriodesChoix[0].EstCochee = true;
        await AttendreAsync(() => vm.Montant is not null);

        vm.Montant = 100000m; // une réduction, jamais avertie

        Assert.Null(vm.AvertissementMontantSuperieurGrille);
    }

    [Fact]
    public void Montant_superieur_sans_aucune_grille_resolue_naffiche_aucun_avertissement()
    {
        // Aucune grille configurée (FakeGrilleTarifaireRepository.MontantSuggere reste null
        // par défaut) : rien à comparer, donc rien à avertir — même philosophie que
        // SuggererMontantAsync (purement une commodité, jamais bloquant ni fabriqué).
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var periode = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var vm = new AssignerFraisViewModel(
            Eleve, [Eleve], [], [type], [periode], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), new FakeEcheancierRepository(), new FakeGrilleTarifaireRepository())
        {
            Montant = 500000m,
        };

        Assert.Null(vm.AvertissementMontantSuperieurGrille);
    }

    [Fact]
    public async Task AssignerAsync_nest_pas_bloque_par_lavertissement_de_depassement_de_grille()
    {
        var type = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, true, null);
        var periode = new PeriodeFraisApiDto(Guid.NewGuid(), "T1", "Trimestre 1", true, null);
        var inscription = new InscriptionApiDto(Guid.NewGuid(), IdEleve, Guid.NewGuid(), Guid.NewGuid(), TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive);
        var grilles = new FakeGrilleTarifaireRepository { MontantSuggere = 150000m };
        var echeanciers = new FakeEcheancierRepository();
        var vm = new AssignerFraisViewModel(
            Eleve, [Eleve], [inscription], [type], [periode], new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), echeanciers, grilles);
        vm.PeriodesChoix[0].EstCochee = true;
        await AttendreAsync(() => vm.Montant is not null);

        vm.Montant = 500000m;
        Assert.NotNull(vm.AvertissementMontantSuperieurGrille);

        await vm.AssignerCommand.ExecuteAsync(null);

        Assert.NotNull(echeanciers.DernierLot);
        Assert.Equal(500000m, echeanciers.DernierLot!.MontantTotal);
    }

    // ---------- Type payé une seule fois par an ----------

    [Fact]
    public void Un_type_annuel_ne_propose_et_ne_coche_que_la_periode_annuelle()
    {
        var annuel = new PeriodeFraisApiDto(Guid.NewGuid(), "ANNUEL", "Annuel", false, null);
        var trimestre = new PeriodeFraisApiDto(Guid.NewGuid(), "TRIMESTRE_1", "Trimestre 1", false, null);
        var scolarite = new TypeFraisApiDto(Guid.NewGuid(), "Scolarité", null, true, true, null, false, null);
        var inscription = new TypeFraisApiDto(Guid.NewGuid(), "Inscription", null, true, false, null, false, null);
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [scolarite, inscription], [trimestre, annuel],
            new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), new FakeEcheancierRepository(), new FakeGrilleTarifaireRepository());

        Assert.Equal(2, vm.PeriodesChoix.Count);
        Assert.Null(vm.AidePeriodes);

        vm.TypeSelectionne = inscription;

        var seule = Assert.Single(vm.PeriodesChoix);
        Assert.Equal(annuel.Id, seule.Periode.Id);
        Assert.True(seule.EstCochee);
        Assert.NotNull(vm.AidePeriodes);

        vm.TypeSelectionne = scolarite;

        Assert.Equal(2, vm.PeriodesChoix.Count);
    }

    [Fact]
    public async Task AjouterTypeAsync_transmet_le_choix_paye_une_fois_par_an()
    {
        var types = new FakeTypeFraisRepository();
        var vm = new AssignerFraisViewModel(Eleve, [Eleve], [], [], [], types, new FakePeriodeFraisRepository(), new FakeEcheancierRepository(), new FakeGrilleTarifaireRepository());

        vm.NouveauTypeNom = "Tenue";
        vm.NouveauTypeAnnuel = true;
        await vm.AjouterTypeCommand.ExecuteAsync(null);

        Assert.False(Assert.Single(types.Creations).Recurrent);
        Assert.False(vm.TypeSelectionne!.Recurrent);
        Assert.False(vm.NouveauTypeAnnuel);
    }
}
