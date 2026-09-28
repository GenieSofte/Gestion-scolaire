using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GenieSoft.Client.Tests;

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
