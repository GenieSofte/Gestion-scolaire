using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using GenieSoft.Client.ViewModels.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Navigation de l'onglet « Frais de scolarité » (RAPPORT.md §100, Phase 1) : trois sections, une seule visible, chacune RELUE quand on l'ouvre — les niveaux
/// ou les types créés ailleurs dans Paramètres n'apparaissaient auparavant qu'après avoir rouvert l'écran.</summary>
[Collection("État applicatif statique séquentiel")]
public class ParametresFraisNavigationTests : IDisposable
{
    public ParametresFraisNavigationTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static async Task AttendreAsync(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
    }

    private sealed class FauxUtilisateurs : IUtilisateurRepository
    {
        public Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<CreerUtilisateurResultat> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<string> ReinitialiserMotDePasseAsync(Guid utilisateurId, string motDePasseAdministrateur, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifAsync(Guid utilisateurId, bool actif, CancellationToken ct) => throw new NotSupportedException();
        public Task AssignerRoleAsync(Guid utilisateurId, Guid roleId, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerMonMotDePasseAsync(ChangerMotDePasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FauxAppareils : IAppareilRepository
    {
        public Task<IReadOnlyList<AppareilApiDto>> ObtenirAppareilsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AppareilApiDto>>([]);
    }

    private static ParametresViewModel CreerParametres(CadreFrais cadre) => new(
        cadre.Etablissement, cadre.TypesEnseignement, new FauxCycles(), new FauxTypesFilieres(), new FauxFilieres(),
        cadre.Types, cadre.Periodes, cadre.Grilles, new FauxAnnees(), new FauxPeriodes(), cadre.Niveaux, new FauxTypesEvaluation(),
        new FauxUtilisateurs(), new FauxAppareils(), new FauxStatutsEleves(), new FauxStatutsEnseignants(),
        new FauxReverification(), cadre.Dependants, cadre.Modale);

    [Fact]
    public async Task Au_demarrage_la_section_Tarifs_est_visible_et_les_trois_sections_se_chargent()
    {
        var cadre = CadreFrais.AvecDonnees();
        var vm = cadre.CreerConteneur();

        await vm.Tarifs.ChargerAsync();
        await vm.Types.ChargerAsync();
        await vm.Periodes.ChargerAsync();

        Assert.Equal("tarifs", vm.SectionCle);
        Assert.True(vm.SectionEstTarifs);
        Assert.False(vm.SectionEstTypes);
        Assert.False(vm.SectionEstPeriodes);
        Assert.Equal(4, vm.Tarifs.Lignes.Count);
        Assert.Equal(2, vm.Types.Types.Count);
        Assert.Equal(2, vm.Periodes.Periodes.Count);
    }

    [Fact]
    public async Task Choisir_une_section_la_montre_et_la_relit()
    {
        var cadre = CadreFrais.AvecDonnees();
        var vm = cadre.CreerConteneur();
        await vm.Types.ChargerAsync();
        var lecturesAvant = cadre.Types.NombreLectures;

        vm.SelectionnerSectionCommand.Execute("types");
        await AttendreAsync(() => cadre.Types.NombreLectures > lecturesAvant);

        Assert.True(vm.SectionEstTypes);
        Assert.False(vm.SectionEstTarifs);
        Assert.True(cadre.Types.NombreLectures > lecturesAvant);

        vm.SelectionnerSectionCommand.Execute("periodes");
        Assert.True(vm.SectionEstPeriodes);
        Assert.False(vm.SectionEstTypes);
    }

    [Fact]
    public void Le_mode_compact_est_propage_aux_trois_sections()
    {
        var vm = CadreFrais.AvecDonnees().CreerConteneur();

        vm.EstCompact = true;

        Assert.True(vm.Tarifs.EstCompact);
        Assert.True(vm.Types.EstCompact);
        Assert.True(vm.Periodes.EstCompact);

        vm.EstCompact = false;

        Assert.False(vm.Tarifs.EstCompact);
    }

    [Fact]
    public async Task Entrer_dans_l_onglet_Frais_relit_la_matrice_et_voit_un_niveau_ajoute_ailleurs()
    {
        var cadre = CadreFrais.AvecDonnees();
        var parametres = CreerParametres(cadre);
        await parametres.Frais.Tarifs.ChargerAsync();
        Assert.Equal(4, parametres.Frais.Tarifs.Lignes.Count);

        // Un niveau créé dans l'onglet Académique pendant que Frais n'est pas affiché.
        cadre.AjouterNiveau("CM2", CycleApi.Primaire);
        parametres.SelectionnerOngletCommand.Execute("frais");
        await AttendreAsync(() => parametres.Frais.Tarifs.Lignes.Count == 5);

        Assert.Equal(5, parametres.Frais.Tarifs.Lignes.Count);
        Assert.Contains(parametres.Frais.Tarifs.Lignes, l => l.NiveauNom == "CM2");
    }

    [Fact]
    public void Le_mode_compact_de_Parametres_atteint_l_onglet_Frais()
    {
        var parametres = CreerParametres(CadreFrais.AvecDonnees());

        parametres.EstCompact = true;

        Assert.True(parametres.Frais.EstCompact);
        Assert.True(parametres.Frais.Tarifs.EstCompact);
    }
}
