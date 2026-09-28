using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Regroupe les tests qui réinitialisent <see cref="ConteneurApplication"/> (état
/// statique global partagé avec <c>App.OnFrameworkInitializationCompleted()</c>, initialisé une
/// seule fois par assemblée par <c>Avalonia.Headless.XUnit</c> — voir TestAppBuilder) et les isole
/// de la parallélisation xUnit : sans ce regroupement, ces tests pourraient s'entrelacer avec
/// <see cref="PiloteConteneurEmploiDuTempsTests"/> et réinitialiser le conteneur avec un
/// fournisseur équivalent pendant que celui-ci s'exécute, masquant une régression du câblage réel
/// dans App.axaml.cs.</summary>
[CollectionDefinition("ConteneurApplication séquentiel", DisableParallelization = true)]
public class ConteneurApplicationCollection;

[Collection("ConteneurApplication séquentiel")]
public class ConteneurApplicationTests
{
    [Fact]
    public void Fournisseur_retourne_le_fournisseur_passe_a_Initialiser()
    {
        var attendu = new ServiceCollection().AjouterServicesGenieSoft().BuildServiceProvider();

        ConteneurApplication.Initialiser(attendu);

        Assert.Same(attendu, ConteneurApplication.Fournisseur);
    }

    [Fact]
    public void Fournisseur_resout_un_service_du_fournisseur_initialise()
    {
        var fournisseur = new ServiceCollection().AjouterServicesGenieSoft().BuildServiceProvider();
        ConteneurApplication.Initialiser(fournisseur);

        var service = ConteneurApplication.Fournisseur.GetRequiredService<ICreneauEdtRepository>();

        Assert.IsType<ServiceCreneauxEdtLocal>(service);
    }
}
