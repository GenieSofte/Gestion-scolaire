using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre ParametresGeneralViewModel, extrait de ParametresViewModel le
/// 2026-09-28 (découpage progressif, voir RAPPORT.md) — mêmes cas que
/// l'ancien ParametresViewModelTests, ViewModel testé directement plutôt
/// qu'à travers la coquille.
/// </summary>
public class ParametresGeneralViewModelTests
{
    private sealed class FakeEtablissementRepository : IEtablissementRepository
    {
        public EtablissementApiDto Etablissement { get; set; } = new(
            Guid.NewGuid(), "Complexe Scolaire Le Sahel", SecteurApi.Prive, "Niamey", null, "+22790000000", "contact@sahel.ne",
            null, "Amadou Sahel", "Directeur", "AG-2026-001", 10m, 5, 60, true, true);

        public ModifierIdentiteEtablissementApiRequest? DerniereModification { get; private set; }

        public Task<EtablissementApiDto> ObtenirEtablissementAsync(CancellationToken ct) => Task.FromResult(Etablissement);

        public Task ModifierIdentiteAsync(ModifierIdentiteEtablissementApiRequest requete, CancellationToken ct)
        {
            DerniereModification = requete;
            return Task.CompletedTask;
        }

        public Task ModifierParametresAcademiquesAsync(ModifierParametresAcademiquesEtablissementApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();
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

    private sealed class FakeCycleActifRepository : IEtablissementCycleActifRepository
    {
        private readonly List<EtablissementCycleActifApiDto> _actifs = [];
        public bool EchouerActivation { get; set; }

        public Task<IReadOnlyList<EtablissementCycleActifApiDto>> ObtenirCyclesActifsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EtablissementCycleActifApiDto>>(_actifs.ToList());

        public Task<Guid> ActiverCycleAsync(ActiverCycleApiRequest requete, CancellationToken ct)
        {
            if (EchouerActivation) throw new AppelApiEchoueException("Déjà activé.");
            var dto = new EtablissementCycleActifApiDto(Guid.NewGuid(), requete.Cycle, DateTime.UtcNow);
            _actifs.Add(dto);
            return Task.FromResult(dto.Id);
        }
    }

    private static (ParametresGeneralViewModel vm, FakeEtablissementRepository etab, FakeTypeEnseignementRepository typesEns, FakeCycleActifRepository cycles) CreerViewModel()
    {
        var etab = new FakeEtablissementRepository();
        var typesEns = new FakeTypeEnseignementRepository();
        var cycles = new FakeCycleActifRepository();
        var vm = new ParametresGeneralViewModel(etab, typesEns, cycles);
        return (vm, etab, typesEns, cycles);
    }

    private static async Task AttendreAsync(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++) await Task.Delay(10);
    }

    [Fact]
    public async Task Constructeur_charge_lidentite_reelle_et_le_secteur_en_lecture_seule()
    {
        var (vm, _, _, _) = CreerViewModel();
        await AttendreAsync(() => vm.NomEtablissement.Length > 0);

        Assert.Equal("Complexe Scolaire Le Sahel", vm.NomEtablissement);
        Assert.Equal("AG-2026-001", vm.NumeroAgrement);
        Assert.True(vm.NumeroAgrementDejaDefini);
        Assert.False(vm.SecteurEstPublic);
        Assert.Equal("Privé", vm.SecteurLibelle);
    }

    [Fact]
    public async Task NumeroAgrementDejaDefini_reste_faux_tant_quaucun_numero_nest_enregistre_puis_se_verrouille_apres_enregistrement()
    {
        // Corrige un vrai trou signalé par l'utilisateur (2026-09-30) : le
        // numéro d'agrément est une référence légale/officielle qui ne
        // devrait plus être modifiable une fois définie — même patron que
        // TypeGeneralActif (ActiverTypeGeneral_active_reellement_puis_devient_non_reactivable
        // ci-dessus) : verrou posé côté ViewModel dès l'enregistrement
        // réussi, sans attendre un rechargement complet de l'écran.
        var etab = new FakeEtablissementRepository { Etablissement = new FakeEtablissementRepository().Etablissement with { NumeroAgrement = null } };
        var vm = new ParametresGeneralViewModel(etab, new FakeTypeEnseignementRepository(), new FakeCycleActifRepository());
        await AttendreAsync(() => vm.NomEtablissement.Length > 0);

        Assert.False(vm.NumeroAgrementDejaDefini);

        vm.NumeroAgrement = "AG-2026-001";
        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);

        Assert.True(vm.NumeroAgrementDejaDefini);
    }

    [Fact]
    public async Task EnregistrerIdentiteAsync_transmet_les_champs_modifies()
    {
        var (vm, etab, _, _) = CreerViewModel();
        await AttendreAsync(() => vm.NomEtablissement.Length > 0);

        vm.NomEtablissement = "CS Le Sahel — Site Niamey";
        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);

        Assert.NotNull(etab.DerniereModification);
        Assert.Equal("CS Le Sahel — Site Niamey", etab.DerniereModification!.Nom);
        Assert.Equal("AG-2026-001", etab.DerniereModification.NumeroAgrement);
        Assert.Equal("Identité enregistrée avec succès.", vm.MessageSuccesIdentite);
        Assert.Null(vm.MessageErreurIdentite);
    }

    [Fact]
    public async Task EnregistrerIdentiteAsync_refuse_un_nom_vide_avec_un_message_dedie()
    {
        var (vm, etab, _, _) = CreerViewModel();
        await AttendreAsync(() => vm.NomEtablissement.Length > 0);

        vm.NomEtablissement = "   ";
        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);

        Assert.Equal("Le nom de l'établissement est obligatoire.", vm.NomEtablissementErreur);
        Assert.NotNull(vm.MessageErreurIdentite);
        Assert.Null(etab.DerniereModification);
    }

    [Fact]
    public async Task EnregistrerIdentiteAsync_refuse_un_email_mal_forme()
    {
        var (vm, _, _, _) = CreerViewModel();
        await AttendreAsync(() => vm.NomEtablissement.Length > 0);

        vm.Email = "pas-un-email";
        await vm.EnregistrerIdentiteCommand.ExecuteAsync(null);

        Assert.Equal("Cette adresse email n'est pas valide.", vm.EmailErreur);
    }

    [Fact]
    public async Task ActiverCyclePrescolaire_active_reellement_puis_devient_non_reactivable()
    {
        var (vm, _, _, cycles) = CreerViewModel();
        await AttendreAsync(() => true);

        await vm.ActiverCyclePrescolaireCommand.ExecuteAsync(null);

        Assert.True(vm.CyclePrescolaireActif);
        Assert.Null(vm.ErreurCycle);

        cycles.EchouerActivation = true;
        await vm.ActiverCyclePrescolaireCommand.ExecuteAsync(null);
        Assert.Null(vm.ErreurCycle);
    }

    [Fact]
    public async Task ActiverTypeGeneral_active_reellement_puis_devient_non_reactivable()
    {
        var (vm, _, typesEns, _) = CreerViewModel();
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
}
