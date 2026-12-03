using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Finances, Travail 2c : la modale « classes et dates limites ».</summary>
public class ReglagesTypeFraisViewModelTests
{
    private sealed class FauxReglages : IServiceReglagesTypeFrais
    {
        public List<(Guid Classe, bool Exclue)> Exclusions { get; } = [];
        public List<DateTime> Dates { get; } = [];
        public ReglagesTypeFrais Reglages { get; } = new("2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 31),
            [new(Guid.NewGuid(), "6e A", "6e", false), new(Guid.NewGuid(), "6e B", "6e", false), new(Guid.NewGuid(), "5e A", "5e", true)],
            [new(Guid.NewGuid(), "1er trimestre", null)]);

        public Task<ReglagesTypeFrais?> ChargerAsync(Guid typeFraisId, CancellationToken ct) => Task.FromResult<ReglagesTypeFrais?>(Reglages);

        public Task<int> DefinirExclusionAsync(Guid typeFraisId, Guid classeId, bool exclue, CancellationToken ct)
        {
            Exclusions.Add((classeId, exclue));
            return Task.FromResult(exclue ? 0 : 3);
        }

        public Task DefinirEcheanceAsync(Guid typeFraisId, Guid periodeId, DateTime dateLimite, CancellationToken ct)
        {
            Dates.Add(dateLimite);
            return Task.CompletedTask;
        }
    }

    private static async Task<(FauxReglages, ReglagesTypeFraisViewModel)> CreerAsync(bool modifiable = true)
    {
        var faux = new FauxReglages();
        var vm = new ReglagesTypeFraisViewModel(faux, Guid.NewGuid(), "Scolarité", modifiable);
        await vm.ChargerAsync();
        return (faux, vm);
    }

    [Fact]
    public async Task Le_resume_compte_les_classes_et_les_exceptions()
    {
        var (faux, vm) = await CreerAsync();
        Assert.Equal("S'applique à 2 classes, 1 exclue.", vm.ResumeClasses);

        var cinquieme = vm.Classes[2]; // l'ordre vient du service
        cinquieme.Recoit = true;
        await vm.BasculerClasseCommand.ExecuteAsync(cinquieme);

        Assert.Equal((cinquieme.ClasseId, false), Assert.Single(faux.Exclusions));
        Assert.Equal("5e A reçoit de nouveau ce frais : 3 frais ont été facturés.", vm.MessageSucces);
        Assert.Equal("S'applique à 3 classes.", vm.ResumeClasses);
    }

    [Fact]
    public async Task Une_date_hors_de_l_annee_est_refusee_sans_rien_enregistrer()
    {
        var (faux, vm) = await CreerAsync();
        var pastille = Assert.Single(vm.Echeances);

        pastille.DateChoisie = new DateTime(2027, 9, 15);

        Assert.Empty(faux.Dates);
        Assert.Equal("La date limite doit tomber dans l'année scolaire.", vm.MessageErreur);
        Assert.Null(pastille.DateChoisie);

        pastille.DateChoisie = new DateTime(2026, 10, 15);
        await Task.Yield();
        Assert.Equal([new DateTime(2026, 10, 15)], faux.Dates);
        Assert.Equal("15 oct. 2026", pastille.DateTexte);
    }

    [Fact]
    public async Task Sans_le_droit_rien_n_est_envoye()
    {
        var (faux, vm) = await CreerAsync(modifiable: false);
        var classe = vm.Classes[1];
        classe.Recoit = false;
        await vm.BasculerClasseCommand.ExecuteAsync(classe);

        Assert.Empty(faux.Exclusions);
        Assert.True(classe.Recoit);
        Assert.Equal(GardeDroits.RefusParametrageFrais, vm.MessageErreur);
    }
}
