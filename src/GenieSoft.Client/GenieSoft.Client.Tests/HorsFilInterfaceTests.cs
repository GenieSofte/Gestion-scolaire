using System;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GenieSoft.Client.Tests;

public interface IServiceEssaiFil
{
    Task<int> LireAsync();
    Task EchouerAsync();
    int Synchrone();
}

public sealed class ServiceEssaiFilLocal : IServiceEssaiFil
{
    public int FilAppel { get; private set; }
    public Task<int> LireAsync() { FilAppel = Environment.CurrentManagedThreadId; return Task.FromResult(42); }
    public Task EchouerAsync() => throw new InvalidOperationException("Impossible d'afficher les classes pour le moment.");
    public int Synchrone() => 7;
}

public class HorsFilInterfaceTests
{
    [AvaloniaFact]
    public async Task Un_service_local_appele_par_un_ecran_rend_le_meme_resultat_et_la_meme_erreur()
    {
        var fournisseur = new ServiceCollection().AddSingleton<IServiceEssaiFil, ServiceEssaiFilLocal>().ExecuterServicesLocauxHorsFilInterface().BuildServiceProvider();
        var service = fournisseur.GetRequiredService<IServiceEssaiFil>();
        var filInterface = Environment.CurrentManagedThreadId;

        Assert.Equal(42, await service.LireAsync());
        Assert.Equal(7, service.Synchrone());
        var erreur = await Assert.ThrowsAsync<InvalidOperationException>(service.EchouerAsync);
        Assert.Equal("Impossible d'afficher les classes pour le moment.", erreur.Message);
        Assert.Equal(filInterface, Environment.CurrentManagedThreadId); // l'écran reprend sur son fil
        Assert.IsNotType<ServiceEssaiFilLocal>(service);
    }

    [AvaloniaFact]
    public async Task La_lecture_part_sur_un_autre_fil_que_celui_de_l_ecran()
    {
        var cible = new ServiceEssaiFilLocal();
        var service = HorsFilInterface<IServiceEssaiFil>.Envelopper(cible);

        await service.LireAsync();

        Assert.NotEqual(Environment.CurrentManagedThreadId, cible.FilAppel);
    }
}
