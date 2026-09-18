using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

public class ModalViewModelBaseTests
{
    private sealed class ModalDeTest : ModalViewModelBase<bool>
    {
        public void DeclencherFermeture(bool resultat) => Fermer(resultat);
    }

    [Fact]
    public void Fermer_Invoque_Le_Callback_Rattache_Avec_Le_Resultat()
    {
        bool? resultatRecu = null;
        var modal = new ModalDeTest();
        modal.Rattacher(r => resultatRecu = r);

        modal.DeclencherFermeture(true);

        Assert.True(resultatRecu);
    }

    [Fact]
    public void Fermer_Sans_Callback_Rattache_Ne_Leve_Aucune_Exception()
    {
        var modal = new ModalDeTest();

        var exception = Record.Exception(() => modal.DeclencherFermeture(true));

        Assert.Null(exception);
    }
}
