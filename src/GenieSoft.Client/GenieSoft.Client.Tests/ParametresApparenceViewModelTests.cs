using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre ParametresApparenceViewModel, extrait de ParametresViewModel le
/// 2026-09-28 (découpage progressif, voir RAPPORT.md) — mêmes cas que
/// l'ancien ParametresViewModelTests, ViewModel testé directement plutôt
/// qu'à travers la coquille. Collection séquentielle : ce ViewModel délègue
/// désormais à ServiceTheme (RAPPORT.md), un état statique partagé avec les
/// tests d'AppShell et de ServiceTheme lui-même.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ParametresApparenceViewModelTests
{
    [Fact]
    public void SelectionnerThemeSombre_met_a_jour_les_proprietes_derivees()
    {
        var vm = new ParametresApparenceViewModel();

        try
        {
            vm.SelectionnerThemeSombreCommand.Execute(null);

            Assert.True(vm.ThemeEstSombre);
            Assert.False(vm.ThemeEstClair);
            Assert.False(vm.ThemeEstSysteme);
        }
        finally
        {
            ServiceTheme.Definir("system");
        }
    }
}
