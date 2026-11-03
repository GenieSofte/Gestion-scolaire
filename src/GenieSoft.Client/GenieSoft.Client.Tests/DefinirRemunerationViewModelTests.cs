using System;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Modale « Salaire prévu » de la fiche enseignant (spec 2026-11-03).</summary>
public class DefinirRemunerationViewModelTests
{
    private static readonly Guid EnseignantId = Guid.NewGuid();

    private static (DefinirRemunerationViewModel Vm, Func<bool?> Resultat) Creer(FakeSalairesRepository salaires, RemunerationApiDto? actuelle = null)
    {
        var vm = new DefinirRemunerationViewModel(EnseignantId, "Zeinabou Moussa", actuelle, salaires);
        bool? resultat = null;
        vm.Rattacher(r => resultat = r);
        return (vm, () => resultat);
    }

    [Fact]
    public async Task Un_montant_vide_affiche_une_erreur_et_n_enregistre_rien()
    {
        var salaires = new FakeSalairesRepository();
        var (vm, resultat) = Creer(salaires);

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("Le salaire doit être strictement positif.", vm.ErreurMontant);
        Assert.Empty(salaires.Remunerations);
        Assert.Null(resultat());
    }

    [Fact]
    public async Task Enregistrer_transmet_le_mode_et_le_montant_puis_ferme()
    {
        var salaires = new FakeSalairesRepository();
        var (vm, resultat) = Creer(salaires);
        vm.EstHoraire = true;
        vm.Montant = 2_000m;

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal(new RemunerationApiDto(EnseignantId, ModeRemuneration.Horaire, 2_000m), Assert.Single(salaires.Remunerations));
        Assert.True(resultat());
    }

    [Fact]
    public async Task Une_erreur_du_service_s_affiche_et_la_modale_reste_ouverte()
    {
        var salaires = new FakeSalairesRepository { Echec = new DomainException("Vous n'avez pas le droit de définir un salaire.") };
        var (vm, resultat) = Creer(salaires);
        vm.Montant = 150_000m;

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("Vous n'avez pas le droit de définir un salaire.", vm.MessageErreur);
        Assert.Null(resultat());
    }

    [Fact]
    public void La_modale_reprend_le_salaire_actuel()
    {
        var (vm, _) = Creer(new FakeSalairesRepository(), new RemunerationApiDto(EnseignantId, ModeRemuneration.Mensuel, 150_000m));

        Assert.False(vm.EstHoraire);
        Assert.Equal(150_000m, vm.Montant);
    }

    [Fact]
    public void Le_libelle_du_montant_suit_le_mode()
    {
        var (vm, _) = Creer(new FakeSalairesRepository());

        Assert.Equal("Salaire du mois (FCFA)", vm.LibelleMontant);
        vm.EstHoraire = true;
        Assert.Equal("Prix d'une heure (FCFA)", vm.LibelleMontant);
    }
}
