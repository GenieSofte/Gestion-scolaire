using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Finances;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la réécriture du 2026-09-20 (recommandation UX/UI validée) :
/// FinancesViewModel affichait jusque-là 10 lignes figées, aucun bouton
/// fonctionnel. Payé/Dû/Solde/Statut sont désormais calculés en direct
/// depuis les échéanciers réels — voir le commentaire de tête de
/// FinancesViewModel pour le raisonnement (jamais depuis
/// GET /api/syntheses-financieres, une synthèse mise en cache qui peut
/// être absente ou périmée).
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class FinancesViewModelTests
{
    private static readonly Guid IdEtablissement = Guid.NewGuid();
    private static readonly Guid IdClasse = Guid.NewGuid();
    private static readonly Guid IdAnnee = Guid.NewGuid();
    private static readonly Guid IdEleveAJour = Guid.NewGuid();
    private static readonly Guid IdEleveEnRetard = Guid.NewGuid();
    private static readonly Guid IdEleveImpaye = Guid.NewGuid();
    private static readonly Guid IdTypeFrais = Guid.NewGuid();
    private static readonly Guid IdPeriodeFrais = Guid.NewGuid();
    private static readonly Guid IdModePaiement = Guid.NewGuid();

    private sealed class FakeEleveRepository : IEleveRepository
    {
        public List<EleveApiDto> Eleves { get; set; } =
        [
            new EleveApiDto(IdEleveAJour, "NE-0001", "Aïcha", "Moussa", Guid.NewGuid(), true),
            new EleveApiDto(IdEleveEnRetard, "NE-0002", "Boubacar", "Issa", Guid.NewGuid(), true),
            new EleveApiDto(IdEleveImpaye, "NE-0003", "Halima", "Garba", Guid.NewGuid(), true),
        ];
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EleveApiDto>>(Eleves.ToList());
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
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([
                new InscriptionApiDto(Guid.NewGuid(), IdEleveAJour, IdAnnee, IdClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
                new InscriptionApiDto(Guid.NewGuid(), IdEleveEnRetard, IdAnnee, IdClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
                new InscriptionApiDto(Guid.NewGuid(), IdEleveImpaye, IdAnnee, IdClasse, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive),
            ]);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeTypeFraisRepository : ITypeFraisRepository
    {
        public Task<IReadOnlyList<TypeFraisApiDto>> ObtenirTypesFraisAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<TypeFraisApiDto>>([new TypeFraisApiDto(IdTypeFrais, "Scolarité", null, true, true, null, true, null)]);
        public Task<Guid> CreerTypeFraisAsync(CreerTypeFraisApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverTypeFraisAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public Task RenommerTypeFraisAsync(Guid id, string nom, CancellationToken ct) => throw new NotSupportedException();
        public Task RestaurerTypeFraisAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public Task DefinirRecurrenceTypeFraisAsync(Guid id, bool recurrent, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakePeriodeFraisRepository : IPeriodeFraisRepository
    {
        public Task<IReadOnlyList<PeriodeFraisApiDto>> ObtenirPeriodesFraisAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<PeriodeFraisApiDto>>([new PeriodeFraisApiDto(IdPeriodeFrais, "T1", "Trimestre 1", true, null)]);
        public Task<Guid> CreerPeriodeFraisAsync(CreerPeriodeFraisApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverPeriodeFraisAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public Task RenommerPeriodeFraisAsync(Guid id, string libelle, CancellationToken ct) => throw new NotSupportedException();
        public Task RestaurerPeriodeFraisAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>RAPPORT.md §74 : non exercée par les tests de ce fichier (aucun n'ouvre la
    /// modale "Assigner des frais"), seule consommatrice de cette dépendance.</summary>
    private sealed class FakeGrilleTarifaireRepository : IGrilleTarifaireRepository
    {
        public Task<IReadOnlyList<GrilleTarifaireApiDto>> ObtenirGrillesTarifairesAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerGrilleTarifaireAsync(CreerGrilleTarifaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierGrilleTarifaireAsync(Guid grilleTarifaireId, ModifierGrilleTarifaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverGrilleTarifaireAsync(Guid grilleTarifaireId, CancellationToken ct) => throw new NotSupportedException();
        public Task<decimal?> ResoudreMontantSuggereAsync(Guid typeFraisId, Guid periodeFraisId, Guid classeId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeModePaiementRepository : IModePaiementRepository
    {
        public Task<IReadOnlyList<ModePaiementApiDto>> ObtenirModesPaiementAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ModePaiementApiDto>>([new ModePaiementApiDto(IdModePaiement, "ESPECES", "Espèces", true, null)]);
        public Task<Guid> CreerModePaiementAsync(CreerModePaiementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverModePaiementAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeEcheancierRepository : IEcheancierRepository
    {
        public List<EcheancierApiDto> Echeanciers { get; set; } = [];
        public Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EcheancierApiDto>>(Echeanciers.ToList());
        public Task<Guid> CreerEcheancierAsync(CreerEcheancierApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> CreerEcheanciersAsync(CreerEcheanciersApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEcheancierAsync(Guid id, ModifierEcheancierApiRequest requete, CancellationToken ct) => throw new NotSupportedException();

        /// <summary>Point 13.2 de l'audit — même calcul que ObtenirAssignationsParEleveHandler
        /// côté serveur, dérivé directement d'Echeanciers (pas de liste séparée à maintenir à jour
        /// dans ce test double).</summary>
        public Task<IReadOnlyList<AssignationEleveApiDto>> ObtenirAssignationsParEleveAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<AssignationEleveApiDto>>(
                Echeanciers.GroupBy(e => e.EleveId).Select(g => new AssignationEleveApiDto(g.Key, g.Count())).ToList());
    }

    private sealed class FakePaiementRepository : IPaiementRepository
    {
        public Task<IReadOnlyList<PaiementApiDto>> ObtenirPaiementsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<PaiementApiDto>>([]);
        public Task<Guid> CreerPaiementAsync(CreerPaiementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> CreerPaiementsAsync(CreerPaiementsApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeRecuRepository : IRecuRepository
    {
        public List<RecuApiDto> Recus { get; set; } = [];
        public Task<IReadOnlyList<RecuApiDto>> ObtenirRecusAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<RecuApiDto>>(Recus.ToList());
    }

    private sealed class FakeCategorieDepenseRepository : ICategorieDepenseRepository
    {
        public List<CategorieDepenseApiDto> Categories { get; set; } = [];
        public Task<IReadOnlyList<CategorieDepenseApiDto>> ObtenirCategoriesDepenseAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<CategorieDepenseApiDto>>(Categories.ToList());
        public Task<Guid> CreerCategorieDepenseAsync(CreerCategorieDepenseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverCategorieDepenseAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeDepenseRepository : IDepenseRepository
    {
        public List<DepenseApiDto> Depenses { get; set; } = [];
        public Task<IReadOnlyList<DepenseApiDto>> ObtenirDepensesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<DepenseApiDto>>(Depenses.ToList());
        public Task<Guid> CreerDepenseAsync(CreerDepenseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task AnnulerDepenseAsync(Guid id, string motifAnnulation, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class RepositoryInterditEleve : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) =>
            throw new InvalidOperationException("Ne doit jamais être appelé sans permission.");
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class RepositoryEnPanneEleve : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) =>
            throw new System.Net.Http.HttpRequestException("réseau coupé");
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>Travail 6b, défaut H1 : une panne de lecture n'affiche jamais « 0 FCFA » (qui ferait croire qu'un élève ne doit rien).</summary>
    [AvaloniaFact]
    public async Task Une_panne_de_lecture_n_affiche_jamais_zero_fcfa()
    {
        SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", [CodesPermission.PaiementConsulter, CodesPermission.DepenseConsulter]);
        try
        {
            var vm = new FinancesViewModel(
                new RepositoryEnPanneEleve(), new FakeClasseRepository(), new FakeInscriptionRepository(),
                new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), new FakeGrilleTarifaireRepository(),
                new FakeModePaiementRepository(), new FakeEcheancierRepository(), new FakePaiementRepository(),
                new FakeRecuRepository(), new FakeCategorieDepenseRepository(), new FakeDepenseRepository());
            for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.NotNull(vm.ErreurChargement);
            var tuiles = new[] { vm.TexteEnRetardStat, vm.TexteEncaisseStat, vm.TexteRecusStat, vm.TexteDepensesStat, vm.TexteSoldeNetStat };
            Assert.All(tuiles, t => Assert.Equal(FinancesViewModel.Indisponible, t));
            Assert.DoesNotContain(tuiles, t => t.Contains('0'));
            Assert.False(vm.EstVideSansFiltre); // pas de « Aucun frais assigné… » qui inciterait à refacturer
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [AvaloniaFact]
    public void Sans_permission_finances_le_chargement_est_refuse_sans_appeler_le_service()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", ["eleve.consulter"]);
        try
        {
            var vm = new FinancesViewModel(
                new RepositoryInterditEleve(), new FakeClasseRepository(), new FakeInscriptionRepository(),
                new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), new FakeGrilleTarifaireRepository(),
                new FakeModePaiementRepository(), new FakeEcheancierRepository(), new FakePaiementRepository(),
                new FakeRecuRepository(), new FakeCategorieDepenseRepository(), new FakeDepenseRepository());

            Assert.Equal("Vous n'avez pas le droit de consulter cet écran. Demandez à un administrateur de le faire.", vm.ErreurChargement);
            Assert.False(vm.EstChargement);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    private static async Task<FinancesViewModel> CreerViewModelPretAsync(FakeEcheancierRepository echeanciers, FakeRecuRepository? recus = null,
        IAnneeScolaireRepository? annees = null)
    {
        SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", [CodesPermission.PaiementConsulter, CodesPermission.DepenseConsulter]);
        var vm = new FinancesViewModel(
            new FakeEleveRepository(), new FakeClasseRepository(), new FakeInscriptionRepository(), new FakeTypeFraisRepository(),
            new FakePeriodeFraisRepository(), new FakeGrilleTarifaireRepository(), new FakeModePaiementRepository(), echeanciers, new FakePaiementRepository(), recus ?? new FakeRecuRepository(),
            new FakeCategorieDepenseRepository(), new FakeDepenseRepository(), serviceAnnees: annees);

        for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);
        return vm;
    }

    private static EcheancierApiDto Echeancier(Guid eleveId, decimal montantTotal, decimal montantPaye, DateTime? echeance) =>
        new(Guid.NewGuid(), eleveId, IdTypeFrais, IdPeriodeFrais, montantTotal, echeance, montantPaye, Math.Max(0, montantTotal - montantPaye), StatutEcheancierApi.Actif);

    [Fact]
    public async Task Statut_est_calcule_en_direct_depuis_lecheance_reelle_pas_depuis_un_champ_stocke()
    {
        try
        {
            var echeanciers = new FakeEcheancierRepository
            {
                Echeanciers =
                [
                    // À jour : soldé.
                    Echeancier(IdEleveAJour, 60000, 60000, DateTime.Today.AddDays(-30)),
                    // En retard : échéance dépassée, partiellement payé.
                    Echeancier(IdEleveEnRetard, 60000, 20000, DateTime.Today.AddDays(-5)),
                    // Impayé : échéance dépassée, rien payé.
                    Echeancier(IdEleveImpaye, 60000, 0, DateTime.Today.AddDays(-40)),
                ],
            };
            var vm = await CreerViewModelPretAsync(echeanciers);

            // FiltreStatut=Tous par défaut (2026-10-07, audit dédié) : les 3 lignes apparaissent.
            Assert.Equal(3, vm.Lignes.Count);

            var ligneAJour = vm.Lignes.Single(l => l.EleveId == IdEleveAJour);
            Assert.Equal(StatutPaiementCalcule.AJour, ligneAJour.Statut);
            Assert.Equal("Réglée", ligneAJour.EcheanceAffichee);

            var ligneEnRetard = vm.Lignes.Single(l => l.EleveId == IdEleveEnRetard);
            Assert.Equal(StatutPaiementCalcule.EnRetard, ligneEnRetard.Statut);

            var ligneImpaye = vm.Lignes.Single(l => l.EleveId == IdEleveImpaye);
            Assert.Equal(StatutPaiementCalcule.Impaye, ligneImpaye.Statut);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    private sealed class AnneesFixes(params AnneeScolaireApiDto[] annees) : IAnneeScolaireRepository
    {
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>(annees);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>RAPPORT.md §153 : la liste montre l'année active ; « Inclure les années précédentes » ajoute la dette de l'an dernier.</summary>
    [Fact]
    public async Task La_liste_montre_l_annee_active_et_les_annees_precedentes_sur_demande()
    {
        try
        {
            var aujourdHui = DateTime.UtcNow.Date;
            var active = new AnneeScolaireApiDto(Guid.NewGuid(), "2026-2027", aujourdHui.AddDays(-60), aujourdHui.AddDays(200));
            var precedente = new AnneeScolaireApiDto(Guid.NewGuid(), "2025-2026", aujourdHui.AddDays(-420), aujourdHui.AddDays(-120));
            var echeanciers = new FakeEcheancierRepository
            {
                Echeanciers =
                [
                    Echeancier(IdEleveAJour, 60000, 0, null) with { AnneeScolaireId = active.Id },
                    Echeancier(IdEleveImpaye, 60000, 0, DateTime.Today.AddDays(-200)) with { AnneeScolaireId = precedente.Id },
                ],
            };
            var vm = await CreerViewModelPretAsync(echeanciers, annees: new AnneesFixes(precedente, active));

            Assert.Equal(IdEleveAJour, Assert.Single(vm.Lignes).EleveId);
            Assert.Equal("Inclure les années avant 2026-2027", vm.TexteAnneesPrecedentes);

            vm.AfficherAnneesPrecedentes = true;
            Assert.Equal(2, vm.Lignes.Count);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Segmented control à 4 positions (2026-10-07, audit dédié) : remplace le chip
    /// binaire d'origine — isole désormais "À jour" seul, et distingue "En retard" d'"Impayé".</summary>
    [Fact]
    public async Task FiltreStatut_isole_chaque_position_independamment()
    {
        try
        {
            var echeanciers = new FakeEcheancierRepository
            {
                Echeanciers =
                [
                    Echeancier(IdEleveAJour, 60000, 60000, DateTime.Today.AddDays(-30)),
                    Echeancier(IdEleveEnRetard, 60000, 20000, DateTime.Today.AddDays(-5)),
                    Echeancier(IdEleveImpaye, 60000, 0, DateTime.Today.AddDays(-40)),
                ],
            };
            var vm = await CreerViewModelPretAsync(echeanciers);

            Assert.Equal(FiltreStatutPaiement.Tous, vm.FiltreStatut);
            Assert.Equal(3, vm.LignesAffichees.Count);

            vm.FiltreStatut = FiltreStatutPaiement.AJour;
            Assert.Single(vm.LignesAffichees);
            Assert.Equal(IdEleveAJour, vm.LignesAffichees[0].EleveId);

            vm.FiltreStatut = FiltreStatutPaiement.EnRetard;
            Assert.Single(vm.LignesAffichees);
            Assert.Equal(IdEleveEnRetard, vm.LignesAffichees[0].EleveId);

            vm.FiltreStatut = FiltreStatutPaiement.Impaye;
            Assert.Single(vm.LignesAffichees);
            Assert.Equal(IdEleveImpaye, vm.LignesAffichees[0].EleveId);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Pagination réelle 20/page (2026-10-07, audit dédié) — même convention
    /// qu'Utilisateurs/Enseignants/Élèves.</summary>
    [Fact]
    public async Task Pagination_decoupe_les_lignes_par_20()
    {
        try
        {
            // 26 élèves réels (connus du FakeEleveRepository), chacun avec un échéancier distinct —
            // RafraichirLignes ignore tout échéancier dont l'élève n'est pas dans _eleves.
            var eleves = Enumerable.Range(0, 26).Select(i => new EleveApiDto(Guid.NewGuid(), $"NE-{i:0000}", "Prenom", $"Nom{i}", Guid.NewGuid(), true)).ToList();
            var echeanciers = new FakeEcheancierRepository
            {
                Echeanciers = eleves.Select(e => Echeancier(e.Id, 60000, 0, DateTime.Today.AddDays(-5))).ToList(),
            };
            SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", [CodesPermission.PaiementConsulter, CodesPermission.DepenseConsulter]);
            var vm = new FinancesViewModel(
                new FakeEleveRepository { Eleves = eleves }, new FakeClasseRepository(), new FakeInscriptionRepository(), new FakeTypeFraisRepository(),
                new FakePeriodeFraisRepository(), new FakeGrilleTarifaireRepository(), new FakeModePaiementRepository(), echeanciers, new FakePaiementRepository(), new FakeRecuRepository(),
                new FakeCategorieDepenseRepository(), new FakeDepenseRepository());
            for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.Equal(26, vm.NombreLignes);
            Assert.Equal(2, vm.NombreDePages);
            Assert.Equal(20, vm.LignesAffichees.Count);

            vm.PageSuivanteCommand.Execute(null);
            Assert.Equal(2, vm.PageActuelle);
            Assert.Equal(6, vm.LignesAffichees.Count);

            vm.PagePrecedenteCommand.Execute(null);
            Assert.Equal(1, vm.PageActuelle);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Recherche_filtre_reellement_les_lignes()
    {
        try
        {
            var echeanciers = new FakeEcheancierRepository
            {
                Echeanciers =
                [
                    Echeancier(IdEleveEnRetard, 60000, 20000, DateTime.Today.AddDays(-5)),
                    Echeancier(IdEleveImpaye, 60000, 0, DateTime.Today.AddDays(-40)),
                ],
            };
            var vm = await CreerViewModelPretAsync(echeanciers);
            Assert.Equal(2, vm.LignesAffichees.Count);

            vm.TermeRecherche = "Garba";
            Assert.Single(vm.LignesAffichees);
            Assert.Equal(IdEleveImpaye, vm.LignesAffichees[0].EleveId);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task TrierPar_solde_trie_reellement_les_lignes()
    {
        try
        {
            var echeanciers = new FakeEcheancierRepository
            {
                Echeanciers =
                [
                    Echeancier(IdEleveEnRetard, 60000, 20000, DateTime.Today.AddDays(-5)), // solde 40000
                    Echeancier(IdEleveImpaye, 60000, 0, DateTime.Today.AddDays(-40)), // solde 60000
                ],
            };
            var vm = await CreerViewModelPretAsync(echeanciers);

            vm.TrierParCommand.Execute("solde");
            Assert.Equal(IdEleveImpaye, vm.LignesAffichees[0].EleveId); // solde décroissant par défaut

            vm.TrierParCommand.Execute("solde");
            Assert.Equal(IdEleveEnRetard, vm.LignesAffichees[0].EleveId); // second clic inverse
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task VoirRecu_positionne_le_contexte_et_demande_la_navigation_seulement_si_un_recu_existe()
    {
        try
        {
            var idRecu = Guid.NewGuid();
            var echeanciers = new FakeEcheancierRepository { Echeanciers = [Echeancier(IdEleveAJour, 60000, 60000, null)] };
            var recus = new FakeRecuRepository { Recus = [new RecuApiDto(idRecu, "REC-2026-000001", IdEleveAJour, Guid.NewGuid(), 60000, null, DateTime.Today, null, false, null)] };
            var vm = await CreerViewModelPretAsync(echeanciers, recus);
            var ligne = vm.Lignes.Single(l => l.EleveId == IdEleveAJour);
            Assert.True(ligne.EstPaye);
            Assert.Equal(idRecu, ligne.DernierRecuId);

            string? cleDemandee = null;
            vm.NavigationDemandee += (_, cle) => cleDemandee = cle;
            vm.VoirRecuCommand.Execute(ligne);

            Assert.Equal("recu", cleDemandee);
            Assert.Equal(idRecu, ContexteRecu.Prochain);
            ContexteRecu.Prochain = null;
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task ConstruireExportCsv_necontient_que_les_lignes_selectionnees()
    {
        try
        {
            var echeanciers = new FakeEcheancierRepository
            {
                Echeanciers =
                [
                    Echeancier(IdEleveEnRetard, 60000, 20000, DateTime.Today.AddDays(-5)),
                    Echeancier(IdEleveImpaye, 60000, 0, DateTime.Today.AddDays(-40)),
                ],
            };
            var vm = await CreerViewModelPretAsync(echeanciers);
            vm.Lignes.Single(l => l.EleveId == IdEleveImpaye).EstSelectionne = true;

            var (nomFichier, contenu) = vm.ConstruireExportCsv();
            var texte = System.Text.Encoding.UTF8.GetString(contenu);

            Assert.Contains(".csv", nomFichier);
            Assert.Contains("Halima Garba", texte);
            Assert.DoesNotContain("Boubacar Issa", texte);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [AvaloniaFact]
    public void ConstructeurParameterless_resout_via_le_conteneur_sans_exception()
    {
        var vm = new FinancesViewModel();

        Assert.NotNull(vm);
    }

    /// <summary>Nouvel onglet "Dépenses" (2026-10-07, audit équipe pluridisciplinaire dédié à
    /// l'interface principale du module Finances, RAPPORT.md) : jusqu'ici, ce module ne traçait
    /// que l'argent qui rentre, jamais celui qui sort.</summary>
    [Fact]
    public async Task OngletDepenses_affiche_les_depenses_reelles_et_les_exclut_du_csv_paiements()
    {
        try
        {
            var idCategorie = Guid.NewGuid();
            var echeanciers = new FakeEcheancierRepository { Echeanciers = [Echeancier(IdEleveAJour, 60000, 60000, null)] };
            SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", [CodesPermission.PaiementConsulter, CodesPermission.DepenseConsulter]);
            var vm = new FinancesViewModel(
                new FakeEleveRepository(), new FakeClasseRepository(), new FakeInscriptionRepository(), new FakeTypeFraisRepository(),
                new FakePeriodeFraisRepository(), new FakeGrilleTarifaireRepository(), new FakeModePaiementRepository(), echeanciers, new FakePaiementRepository(), new FakeRecuRepository(),
                new FakeCategorieDepenseRepository { Categories = [new CategorieDepenseApiDto(idCategorie, "Eau", false, IdEtablissement)] },
                new FakeDepenseRepository { Depenses = [new DepenseApiDto(Guid.NewGuid(), idCategorie, IdModePaiement, 15000, DateTime.Today, "SONABEL", "FAC-1", null, null, null, false, null)] });
            for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);

            Assert.Equal(OngletFinances.Paiements, vm.OngletActif);
            vm.AfficherOngletDepensesCommand.Execute(null);
            Assert.True(vm.EstOngletDepenses);

            Assert.Single(vm.LignesDepensesAffichees);
            var ligne = vm.LignesDepensesAffichees[0];
            Assert.Equal("Eau", ligne.CategorieNom);
            Assert.Equal("SONABEL", ligne.Fournisseur);
            Assert.Equal("Espèces", ligne.ModePaiementLibelle);

            Assert.Equal("15 000 FCFA", vm.TexteDepensesStat);
            Assert.Equal("45 000 FCFA", vm.TexteSoldeNetStat); // 60000 encaissé - 15000 dépenses

            ligne.EstSelectionne = true;
            var (nomFichier, contenu) = vm.ConstruireExportCsv();
            var texte = System.Text.Encoding.UTF8.GetString(contenu);

            Assert.Equal($"depenses-{DateTime.Today:yyyy-MM-dd}.csv", nomFichier);
            Assert.Contains("SONABEL", texte);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Filtre de classe dédié (2026-10-07, audit dédié) — jusqu'ici, "classe" n'était
    /// qu'un terme de recherche libre parmi d'autres.</summary>
    [Fact]
    public async Task FiltreClasse_isole_reellement_les_lignes()
    {
        try
        {
            var echeanciers = new FakeEcheancierRepository
            {
                Echeanciers =
                [
                    Echeancier(IdEleveAJour, 60000, 60000, DateTime.Today.AddDays(-30)),
                    Echeancier(IdEleveEnRetard, 60000, 20000, DateTime.Today.AddDays(-5)),
                ],
            };
            var vm = await CreerViewModelPretAsync(echeanciers);

            Assert.Equal(2, vm.LignesAffichees.Count);
            Assert.Contains("Toutes les classes", vm.ClassesDisponibles);
            Assert.Contains("3ème A", vm.ClassesDisponibles);

            vm.ClasseFiltre = "3ème A";
            Assert.Equal(2, vm.LignesAffichees.Count); // les deux élèves de ce jeu de données sont dans cette classe

            vm.ClasseFiltre = "Classe inexistante";
            Assert.Empty(vm.LignesAffichees);

            vm.ClasseFiltre = "Toutes les classes";
            Assert.Equal(2, vm.LignesAffichees.Count);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [AvaloniaFact]
    public void Les_actions_de_finances_ne_sont_proposees_qu_avec_leur_droit()
    {
        FinancesViewModel Creer() => new(
            new RepositoryInterditEleve(), new FakeClasseRepository(), new FakeInscriptionRepository(),
            new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), new FakeGrilleTarifaireRepository(),
            new FakeModePaiementRepository(), new FakeEcheancierRepository(), new FakePaiementRepository(),
            new FakeRecuRepository(), new FakeCategorieDepenseRepository(), new FakeDepenseRepository());
        try
        {
            SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", []);
            var sans = Creer();
            Assert.False(sans.PeutEnregistrerPaiement);
            Assert.False(sans.PeutAssignerFrais);
            Assert.False(sans.PeutEnregistrerDepense);
            Assert.False(sans.PeutAnnulerDepense);

            SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test",
                [CodesPermission.PaiementCreer, CodesPermission.FraisParametrer, CodesPermission.DepenseCreer, CodesPermission.DepenseAnnuler]);
            var avec = Creer();
            Assert.True(avec.PeutEnregistrerPaiement);
            Assert.True(avec.PeutAssignerFrais);
            Assert.True(avec.PeutEnregistrerDepense);
            Assert.True(avec.PeutAnnulerDepense);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    // ----- Onglet « Salaires » (spec 2026-11-03) -----

    private sealed class FakeEnseignantSalairesRepository : IEnseignantRepository
    {
        public List<EnseignantApiDto> Enseignants { get; } = [];
        public int NombreLectures { get; private set; }
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
        {
            NombreLectures++;
            return Task.FromResult<IReadOnlyList<EnseignantApiDto>>(Enseignants.ToList());
        }
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    }

    private static readonly Guid IdAmadou = Guid.NewGuid();
    private static readonly Guid IdZeinabou = Guid.NewGuid();

    private static async Task<(FinancesViewModel Vm, FakeSalairesRepository Salaires, FakeEnseignantSalairesRepository Enseignants)> CreerAvecSalairesAsync(
        string[] permissions, IEnumerable<DepenseApiDto>? depenses = null)
    {
        SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", permissions);
        var salaires = new FakeSalairesRepository();
        salaires.Remunerations.Add(new RemunerationApiDto(IdAmadou, GenieSoft.Domain.Enums.ModeRemuneration.Mensuel, 150_000m));
        salaires.Remunerations.Add(new RemunerationApiDto(IdZeinabou, GenieSoft.Domain.Enums.ModeRemuneration.Mensuel, 100_000m));
        var enseignants = new FakeEnseignantSalairesRepository();
        enseignants.Enseignants.Add(new EnseignantApiDto(IdAmadou, "Amadou", "Ibrahim", Guid.NewGuid(), true, null, null, null, null, null));
        enseignants.Enseignants.Add(new EnseignantApiDto(IdZeinabou, "Zeinabou", "Moussa", Guid.NewGuid(), true, null, null, null, null, null));
        var repositoryDepenses = new FakeDepenseRepository { Depenses = depenses?.ToList() ?? [] };
        var vm = new FinancesViewModel(
            new FakeEleveRepository(), new FakeClasseRepository(), new FakeInscriptionRepository(), new FakeTypeFraisRepository(),
            new FakePeriodeFraisRepository(), new FakeGrilleTarifaireRepository(), new FakeModePaiementRepository(), new FakeEcheancierRepository(),
            new FakePaiementRepository(), new FakeRecuRepository(), new FakeCategorieDepenseRepository(), repositoryDepenses, salaires, enseignants);
        for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);
        return (vm, salaires, enseignants);
    }

    private static DepenseApiDto SalairePaye(Guid enseignantId, decimal montant, DateTime mois) =>
        new(Guid.NewGuid(), GenieSoft.Domain.Entities.CategorieDepense.IdSalairesEnseignants, IdModePaiement, montant, mois.AddDays(3), "x",
            null, null, null, null, false, null, enseignantId, CalculSalaires.Mois(mois), null);

    [Fact]
    public async Task Sans_depense_consulter_l_onglet_salaires_est_masque_et_rien_n_est_lu()
    {
        try
        {
            var (vm, salaires, enseignants) = await CreerAvecSalairesAsync([CodesPermission.PaiementConsulter]);

            Assert.False(vm.VoitSalaires);
            Assert.Equal(0, salaires.NombreLectures);
            Assert.Equal(0, enseignants.NombreLectures);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task L_onglet_liste_les_enseignants_du_mois_avec_leurs_totaux()
    {
        try
        {
            var (vm, _, _) = await CreerAvecSalairesAsync([CodesPermission.DepenseConsulter], [SalairePaye(IdAmadou, 100_000m, DateTime.Today)]);

            Assert.True(vm.VoitSalaires);
            Assert.Equal(["Amadou Ibrahim", "Zeinabou Moussa"], vm.LignesSalaires.Select(l => l.Nom).ToArray());
            Assert.Equal("Partiel", vm.LignesSalaires[0].EtatAffiche);
            Assert.Equal("50 000 FCFA", vm.LignesSalaires[0].ResteAffiche);
            Assert.Equal("250 000 FCFA", vm.TotalPrevuSalaires);
            Assert.Equal("100 000 FCFA", vm.TotalPayeSalaires);
            Assert.Equal("150 000 FCFA", vm.TotalResteSalaires);
            Assert.False(vm.PeutPayerSalaire);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Changer_de_mois_recalcule_les_lignes()
    {
        try
        {
            var (vm, _, _) = await CreerAvecSalairesAsync([CodesPermission.DepenseConsulter], [SalairePaye(IdAmadou, 150_000m, DateTime.Today)]);
            Assert.Equal("Payé", vm.LignesSalaires[0].EtatAffiche);

            vm.MoisPrecedentSalairesCommand.Execute(null);

            Assert.Equal("Non payé", vm.LignesSalaires[0].EtatAffiche);
            Assert.Equal("0 FCFA", vm.TotalPayeSalaires);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Travail 7b : le bandeau de l'année tombe juste au franc près, Encaissé + Reste = Global, même avec un trop-payé,
    /// un frais annulé (dû 0) et une réduction.</summary>
    [Fact]
    public void Bilan_annee_encaisse_plus_reste_egale_global_au_franc_pres()
    {
        var a = Guid.NewGuid(); var b = Guid.NewGuid(); var c = Guid.NewGuid();
        var hier = new DateTime(2026, 12, 2);
        EcheancierApiDto[] frais =
        [
            Echeancier(a, 50000, 20000, hier),                                     // 30 000 en retard
            Echeancier(b, 40000, 45000, null),                                     // 5 000 de crédit
            Echeancier(c, 30000, 0, null) with { MontantReduction = 5000 },        // réduction active : dû 25 000
            Echeancier(c, 10000, 0, hier) with { MontantReduction = 0, NetDuCalcule = 0 }, // annulé : ne doit plus rien
        ];

        var bilan = BilanAnnee.Calculer(frais, new DateTime(2026, 12, 3));

        Assert.Equal(115000m, bilan.Global);
        Assert.Equal(bilan.Global, bilan.Encaisse + bilan.Reste);
        Assert.Equal(60000m, bilan.Encaisse);
        Assert.Equal(55000m, bilan.Reste);
        Assert.Equal(30000m, bilan.EnRetard);
        Assert.Equal(5000m, bilan.Reductions);
        Assert.Equal(5000m, bilan.Credit);
        Assert.Equal(3, bilan.NombreEleves);
        Assert.Equal("115 000 FCFA", bilan.TexteGlobal);
    }

    /// <summary>Travail 17a : l'exonération est comptée à part (accordé aux familles), l'annulation non ; le payé avant l'exonération reste du crédit.</summary>
    [Fact]
    public void Bilan_annee_compte_les_exonerations_a_part_sans_les_annulations()
    {
        var a = Guid.NewGuid(); var b = Guid.NewGuid(); var c = Guid.NewGuid();
        EcheancierApiDto[] frais =
        [
            Echeancier(a, 30000, 0, null) with { NetDuCalcule = 0, Etat = GenieSoft.Domain.Enums.EtatEcheancier.Exonere },
            Echeancier(b, 20000, 5000, null) with { NetDuCalcule = 0, Etat = GenieSoft.Domain.Enums.EtatEcheancier.Exonere },
            Echeancier(c, 10000, 0, null) with { NetDuCalcule = 0, Etat = GenieSoft.Domain.Enums.EtatEcheancier.Annule },
            Echeancier(c, 40000, 0, null) with { MontantReduction = 4000 },
        ];

        var bilan = BilanAnnee.Calculer(frais, new DateTime(2026, 12, 3));

        Assert.Equal(45000m, bilan.Exonerations);
        Assert.Equal(2, bilan.ElevesExoneres);
        Assert.Equal(4000m, bilan.Reductions);
        Assert.Equal(1, bilan.ElevesReduits);
        Assert.Equal(5000m, bilan.Credit);
        Assert.Equal(36000m, bilan.Global);
        Assert.Equal(bilan.Global, bilan.Encaisse + bilan.Reste);
        Assert.Equal("49 000 FCFA", bilan.TexteAccorde);
        Assert.Equal("45 000 FCFA · 2 élèves", bilan.TexteExonerationsDetail);
    }

    [Fact]
    public async Task Le_bandeau_de_lannee_est_vide_en_cas_de_panne_et_rempli_apres_lecture()
    {
        SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", [CodesPermission.PaiementConsulter, CodesPermission.DepenseConsulter]);
        try
        {
            var enPanne = new FinancesViewModel(
                new RepositoryEnPanneEleve(), new FakeClasseRepository(), new FakeInscriptionRepository(),
                new FakeTypeFraisRepository(), new FakePeriodeFraisRepository(), new FakeGrilleTarifaireRepository(),
                new FakeModePaiementRepository(), new FakeEcheancierRepository(), new FakePaiementRepository(),
                new FakeRecuRepository(), new FakeCategorieDepenseRepository(), new FakeDepenseRepository());
            for (var i = 0; i < 100 && enPanne.EstChargement; i++) await Task.Delay(10);
            Assert.Null(enPanne.Bilan);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }

        try
        {
            var vm = await CreerViewModelPretAsync(new FakeEcheancierRepository { Echeanciers = [Echeancier(IdEleveAJour, 60000, 20000, null)] });
            Assert.NotNull(vm.Bilan);
            Assert.Equal(60000m, vm.Bilan!.Global);
            Assert.Equal(40000m, vm.Bilan.Reste);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Travail 9a : filtré, le bandeau montre le montant des seules lignes visibles et sa part de l'année ; sans filtre, l'année.</summary>
    [Fact]
    public async Task Travail9a_le_bandeau_suit_les_filtres_et_revient_a_l_annee()
    {
        try
        {
            var vm = await CreerViewModelPretAsync(new FakeEcheancierRepository
            {
                Echeanciers = [Echeancier(IdEleveAJour, 60000, 20000, null), Echeancier(IdEleveEnRetard, 40000, 0, null)],
            });
            Assert.False(vm.BilanEstFiltre);
            Assert.Equal(100000m, vm.Bilan!.Global);

            vm.TermeRecherche = "NE-0002";

            Assert.True(vm.BilanEstFiltre);
            Assert.Equal(40000m, vm.Bilan!.Global);
            Assert.Equal("40 % du total de l'année (100 000 FCFA)", vm.TextePartAnnee);
            Assert.StartsWith("Sélection filtrée", vm.TexteBilanAnnee);

            vm.EffacerFiltresCommand.Execute(null);

            Assert.False(vm.BilanEstFiltre);
            Assert.Equal(100000m, vm.Bilan!.Global);
            Assert.StartsWith("À encaisser cette année", vm.TexteBilanAnnee);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
}
