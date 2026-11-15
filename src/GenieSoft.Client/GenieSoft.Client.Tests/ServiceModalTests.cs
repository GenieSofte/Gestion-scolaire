using System;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

public class ServiceModalTests
{
    private sealed class ModalDeTest : ModalViewModelBase<string>
    {
        public void Terminer(string? resultat) => Fermer(resultat);
    }

    [Fact]
    public async Task OuvrirAsync_Assigne_ModalActif_Puis_Le_Remet_A_Null_Apres_Fermeture()
    {
        var service = new ServiceModal();
        var modal = new ModalDeTest();

        var tache = service.OuvrirAsync(modal);
        Assert.Same(modal, service.ModalActif);

        modal.Terminer("ok");
        var resultat = await tache;

        Assert.Equal("ok", resultat);
        Assert.Null(service.ModalActif);
    }

    [Fact]
    public async Task OuvrirAsync_Leve_Si_Une_Modal_Est_Deja_Active()
    {
        var service = new ServiceModal();
        _ = service.OuvrirAsync(new ModalDeTest());

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.OuvrirAsync(new ModalDeTest()));
    }

    [Fact]
    public void Instance_Retourne_Toujours_La_Meme_Instance()
    {
        Assert.Same(ServiceModal.Instance, ServiceModal.Instance);
    }

    [Fact]
    public async Task La_deconnexion_ferme_la_modal_ouverte_au_lieu_de_planter()
    {
        var service = new ServiceModal();
        var guide = service.OuvrirAsync(new ModalDeTest());

        var confirmation = ServiceDeconnexion.DemanderAsync(service);

        Assert.Null(await guide);
        Assert.IsType<ConfirmationViewModel>(service.ModalActif);
        Assert.False(confirmation.IsCompleted);
    }
}
