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
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>([
                new EleveApiDto(IdEleveAJour, "NE-0001", "Aïcha", "Moussa", Guid.NewGuid(), true),
                new EleveApiDto(IdEleveEnRetard, "NE-0002", "Boubacar", "Issa", Guid.NewGuid(), true),
                new EleveApiDto(IdEleveImpaye, "NE-0003", "Halima", "Garba", Guid.NewGuid(), true),
            ]);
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
    }

    private sealed class FakePeriodeFraisRepository : IPeriodeFraisRepository
    {
        public Task<IReadOnlyList<PeriodeFraisApiDto>> ObtenirPeriodesFraisAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<PeriodeFraisApiDto>>([new PeriodeFraisApiDto(IdPeriodeFrais, "T1", "Trimestre 1", true, null)]);
        public Task<Guid> CreerPeriodeFraisAsync(CreerPeriodeFraisApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverPeriodeFraisAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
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
    }

    private sealed class FakePaiementRepository : IPaiementRepository
    {
        public Task<IReadOnlyList<PaiementApiDto>> ObtenirPaiementsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<PaiementApiDto>>([]);
        public Task<Guid> CreerPaiementAsync(CreerPaiementApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeRecuRepository : IRecuRepository
    {
        public List<RecuApiDto> Recus { get; set; } = [];
        public Task<IReadOnlyList<RecuApiDto>> ObtenirRecusAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<RecuApiDto>>(Recus.ToList());
    }

    private static async Task<FinancesViewModel> CreerViewModelPretAsync(FakeEcheancierRepository echeanciers, FakeRecuRepository? recus = null)
    {
        SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", []);
        var vm = new FinancesViewModel(
            new FakeEleveRepository(), new FakeClasseRepository(), new FakeInscriptionRepository(), new FakeTypeFraisRepository(),
            new FakePeriodeFraisRepository(), new FakeModePaiementRepository(), echeanciers, new FakePaiementRepository(), recus ?? new FakeRecuRepository());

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
                    Echeancier(IdEleveImpaye, 60000, 0, DateTime.Today.AddDays(-5)),
                ],
            };
            var vm = await CreerViewModelPretAsync(echeanciers);

            // FiltreStatutVisible=true par défaut : seuls En retard/Impayé apparaissent.
            vm.FiltreStatutVisible = false;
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

    [Fact]
    public async Task FiltreStatutParDefaut_ne_montre_que_les_lignes_non_a_jour()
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

            Assert.True(vm.FiltreStatutVisible);
            Assert.Single(vm.Lignes);
            Assert.Equal(IdEleveEnRetard, vm.Lignes[0].EleveId);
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
                    Echeancier(IdEleveImpaye, 60000, 0, DateTime.Today.AddDays(-5)),
                ],
            };
            var vm = await CreerViewModelPretAsync(echeanciers);
            Assert.Equal(2, vm.Lignes.Count);

            vm.TermeRecherche = "Garba";
            Assert.Single(vm.Lignes);
            Assert.Equal(IdEleveImpaye, vm.Lignes[0].EleveId);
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
                    Echeancier(IdEleveImpaye, 60000, 0, DateTime.Today.AddDays(-5)), // solde 60000
                ],
            };
            var vm = await CreerViewModelPretAsync(echeanciers);

            vm.TrierParCommand.Execute("solde");
            Assert.Equal(IdEleveImpaye, vm.Lignes[0].EleveId); // solde décroissant par défaut

            vm.TrierParCommand.Execute("solde");
            Assert.Equal(IdEleveEnRetard, vm.Lignes[0].EleveId); // second clic inverse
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
            vm.FiltreStatutVisible = false;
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
                    Echeancier(IdEleveImpaye, 60000, 0, DateTime.Today.AddDays(-5)),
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
}
