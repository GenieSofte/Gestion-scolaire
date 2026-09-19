using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

public class ConfirmationViewModelTests
{
    [Fact]
    public async Task ConfirmerCommand_Execute_Invoque_Action_Puis_Ferme_Avec_Vrai()
    {
        var actionInvoquee = false;
        bool? resultatFermeture = null;
        var modal = new ConfirmationViewModel(
            "Archiver ?", "Confirmez-vous ?",
            _ => { actionInvoquee = true; return Task.CompletedTask; },
            "Confirmer", "Annuler", destructif: true);
        modal.Rattacher(r => resultatFermeture = r);

        await modal.ConfirmerCommand.ExecuteAsync(null);

        Assert.True(actionInvoquee);
        Assert.True(resultatFermeture);
        Assert.False(modal.EstEnCours);
        Assert.Null(modal.MessageErreur);
    }

    [Fact]
    public async Task ConfirmerCommand_Sur_Echec_Affiche_MessageErreur_Sans_Fermer()
    {
        var fermetureAppelee = false;
        var modal = new ConfirmationViewModel(
            "Archiver ?", "Confirmez-vous ?",
            _ => throw new AppelApiEchoueException("Le serveur a refusé la requête."),
            "Confirmer", "Annuler", destructif: true);
        modal.Rattacher(_ => fermetureAppelee = true);

        await modal.ConfirmerCommand.ExecuteAsync(null);

        Assert.False(fermetureAppelee);
        Assert.Equal("Le serveur a refusé la requête.", modal.MessageErreur);
        Assert.False(modal.EstEnCours);
    }

    [Fact]
    public void AnnulerCommand_Execute_Ferme_Avec_Faux()
    {
        bool? resultatFermeture = null;
        var modal = new ConfirmationViewModel(
            "Titre", "Message", _ => Task.CompletedTask, "Confirmer", "Annuler", destructif: false);
        modal.Rattacher(r => resultatFermeture = r);

        modal.AnnulerCommand.Execute(null);

        Assert.False(resultatFermeture);
    }

    [Fact]
    public async Task ConfirmerAsync_Du_Service_Retourne_Vrai_Quand_Confirme()
    {
        var service = new ServiceModal();

        var tache = service.ConfirmerAsync("Titre", "Message", _ => Task.CompletedTask, destructif: true);
        var modal = Assert.IsType<ConfirmationViewModel>(service.ModalActif);
        await modal.ConfirmerCommand.ExecuteAsync(null);

        Assert.True(await tache);
    }
}
