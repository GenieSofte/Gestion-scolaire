using GenieSoft.Client.ViewModels.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre ParametresApparenceViewModel, extrait de ParametresViewModel le
/// 2026-09-28 (découpage progressif, voir RAPPORT.md) — mêmes cas que
/// l'ancien ParametresViewModelTests, ViewModel testé directement plutôt
/// qu'à travers la coquille.
/// </summary>
public class ParametresApparenceViewModelTests
{
    [Fact]
    public void SelectionnerThemeSombre_met_a_jour_les_proprietes_derivees()
    {
        var vm = new ParametresApparenceViewModel();

        vm.SelectionnerThemeSombreCommand.Execute(null);

        Assert.True(vm.ThemeEstSombre);
        Assert.False(vm.ThemeEstClair);
        Assert.False(vm.ThemeEstSysteme);
    }
}
