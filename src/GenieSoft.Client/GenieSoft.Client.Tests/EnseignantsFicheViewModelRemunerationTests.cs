using System;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Enums;
using Xunit;
using static GenieSoft.Client.Tests.FicheEnseignantFabrique;

namespace GenieSoft.Client.Tests;

/// <summary>Carte « Rémunération » de la fiche enseignant (spec 2026-11-03) : réservée à qui consulte les dépenses.</summary>
[Collection("État applicatif statique séquentiel")]
public class EnseignantsFicheViewModelRemunerationTests : IDisposable
{
    public void Dispose() => Nettoyer();

    [Fact]
    public async Task Sans_depense_consulter_la_carte_est_masquee_et_le_salaire_n_est_pas_lu()
    {
        var salaires = new FakeSalairesRepository();

        var (vm, _, _, _, _) = await CreerAsync(permissions: [CodesPermission.EnseignantModifier], salaires: salaires);

        Assert.False(vm.VoitRemuneration);
        Assert.Equal(0, salaires.NombreLectures);
    }

    [Fact]
    public async Task Avec_depense_consulter_la_carte_affiche_le_salaire_prevu()
    {
        var salaires = new FakeSalairesRepository();
        var (vm, _, _, _, identite) = await CreerAsync(
            preparer: s => salaires.Remunerations.Add(new RemunerationApiDto(s.Identite!.Id, ModeRemuneration.Mensuel, 150_000m)),
            permissions: [CodesPermission.DepenseConsulter], salaires: salaires);

        Assert.True(vm.VoitRemuneration);
        Assert.Equal("150 000 FCFA par mois", vm.RemunerationAffichee);
        Assert.False(vm.PeutDefinirRemuneration);
        Assert.Equal(identite.Id, salaires.Remunerations[0].EnseignantId);
    }

    [Fact]
    public async Task Sans_salaire_prevu_le_bouton_propose_de_le_definir()
    {
        var (vm, _, _, _, _) = await CreerAsync(
            permissions: [CodesPermission.DepenseConsulter, CodesPermission.DepenseCreer], salaires: new FakeSalairesRepository());

        Assert.True(vm.PeutDefinirRemuneration);
        Assert.Equal("Aucun salaire prévu", vm.RemunerationAffichee);
        Assert.Equal("Définir", vm.LibelleBoutonRemuneration);
    }

    [Fact]
    public async Task Avec_un_salaire_prevu_le_bouton_propose_de_le_modifier()
    {
        var salaires = new FakeSalairesRepository();
        var (vm, _, _, _, _) = await CreerAsync(
            preparer: s => salaires.Remunerations.Add(new RemunerationApiDto(s.Identite!.Id, ModeRemuneration.Horaire, 2_000m)),
            permissions: [CodesPermission.DepenseConsulter, CodesPermission.DepenseCreer], salaires: salaires);

        Assert.Equal("2 000 FCFA de l'heure", vm.RemunerationAffichee);
        Assert.Equal("Modifier", vm.LibelleBoutonRemuneration);
    }
}
