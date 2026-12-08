using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Finances, Travail 3c : la fenêtre annonce ce que « Appliquer » facture, et n'applique rien quand personne ne serait facturé.</summary>
[Collection("État applicatif statique séquentiel")]
public class AjouterFraisFacultatifViewModelTests : IDisposable
{
    public AjouterFraisFacultatifViewModelTests() =>
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Test", [CodesPermission.FraisParametrer]);

    public void Dispose() => SessionUtilisateur.Fermer();

    private sealed class Faux(ApercuFraisFacultatif apercu, IReadOnlyList<ChoixFrais>? classes = null, IReadOnlySet<Guid>? concernees = null) : IServiceFraisFacultatifs
    {
        public int Applications;
        public Task<(IReadOnlyList<ChoixFrais> Types, IReadOnlyList<ChoixFrais> Classes)> ChargerAsync(CancellationToken ct) =>
            Task.FromResult<(IReadOnlyList<ChoixFrais>, IReadOnlyList<ChoixFrais>)>(([new ChoixFrais(Guid.NewGuid(), "Cantine")], classes ?? []));
        public Task<IReadOnlySet<Guid>> ClassesConcerneesAsync(Guid t, CancellationToken ct) =>
            Task.FromResult(concernees ?? (IReadOnlySet<Guid>)(classes ?? []).Select(c => c.Id).ToHashSet());
        public Task<ApercuFraisFacultatif> ApercuAsync(Guid t, IReadOnlyCollection<Guid>? e, Guid? c, CancellationToken ct) => Task.FromResult(apercu);
        public Task<ApercuFraisFacultatif> AppliquerAsync(Guid t, IReadOnlyCollection<Guid>? e, Guid? c, CancellationToken ct)
        {
            Applications++;
            return Task.FromResult(apercu);
        }
    }

    [Fact]
    public async Task L_apercu_et_le_resultat_annoncent_le_meme_total()
    {
        var service = new Faux(new ApercuFraisFacultatif(3, 1, 60_000m));
        var vm = new AjouterFraisFacultatifViewModel(service, null, null);
        await vm.ChargerAsync();
        await vm.CalculerApercuAsync();

        Assert.Equal("3 élèves seront facturés, 1 élève ignoré (déjà facturé ou sans tarif).", vm.ApercuTexte);
        Assert.Contains("60", vm.TotalTexte);
        await vm.AppliquerCommand.ExecuteAsync(null);
        Assert.Equal(1, service.Applications);
        Assert.StartsWith("3 élèves facturés : ", vm.Resultat);
    }

    [Fact]
    public async Task Personne_a_facturer_bloque_appliquer()
    {
        var vm = new AjouterFraisFacultatifViewModel(new Faux(new ApercuFraisFacultatif(0, 2, 0m)), [Guid.NewGuid()], "Fati Issa");
        await vm.ChargerAsync();
        await vm.CalculerApercuAsync();

        Assert.False(vm.AppliquerCommand.CanExecute(null));
        Assert.StartsWith("Aucun élève ne sera facturé", vm.ApercuTexte);
        Assert.False(vm.ChoixClasseVisible);
    }
}
