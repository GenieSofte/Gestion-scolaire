using System;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.EmploiDuTemps;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Preuve de bout en bout du pilote de migration DI (2026-09-28, voir
/// docs/superpowers/specs/2026-09-28-conteneur-injection-dependances-design.md) :
/// [AvaloniaFact] démarre la vraie App (voir TestAppBuilder), donc
/// App.OnFrameworkInitializationCompleted() — et par conséquent
/// ConteneurApplication.Initialiser — s'exécute réellement avant chaque
/// test de cette classe. Si le câblage était oublié ou la résolution de
/// ICreneauEdtRepository mal enregistrée, la construction ci-dessous
/// lèverait une exception (InvalidOperationException ou
/// InvalidOperationException de Microsoft.Extensions.DependencyInjection
/// si le service n'est pas enregistré).
/// </summary>
public class PiloteConteneurEmploiDuTempsTests
{
    [AvaloniaFact]
    public void EmploiDuTempsViewModel_parameterless_se_construit_sans_exception()
    {
        var vm = new EmploiDuTempsViewModel();

        Assert.NotNull(vm);
    }

    [AvaloniaFact]
    public void CreneauEdtViewModel_creation_se_construit_sans_exception()
    {
        var vm = new CreneauEdtViewModel(creneauxExistants: [], classePreselectionnee: null, enseignantPreselectionne: null);

        Assert.NotNull(vm);
    }

    [AvaloniaFact]
    public void CreneauEdtViewModel_modification_se_construit_sans_exception()
    {
        var creneau = new CreneauEdtApiDto(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), "Salle 1");

        var vm = new CreneauEdtViewModel([], creneau, "6e A");

        Assert.NotNull(vm);
    }
}
