using System.Linq;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.ViewModels;
using GenieSoft.Client.ViewModels.Auth;
using GenieSoft.Client.Views.Auth;
using Xunit;

namespace GenieSoft.Client.Tests.ViewModels.Auth;

/// <summary>Le lien « Mot de passe oublié ? » de la connexion mène au vrai écran de récupération, et on en revient (avant le lot 2, le lien
/// n'ouvrait qu'une bulle de texte et l'écran n'était joignable que par le menu de démonstration).</summary>
[Collection("État applicatif statique séquentiel")]
public class NavigationMotDePasseOublieTests
{
    [AvaloniaFact]
    public void De_la_connexion_au_mot_de_passe_oublie_et_retour()
    {
        var principal = new MainViewModel();
        principal.EcranSelectionne = principal.Ecrans.Single(e => e.Nom == "Connexion");
        var connexion = Assert.IsType<ConnexionView>(principal.EcranActuel);

        ((ConnexionViewModel)connexion.DataContext!).OuvrirMotDePasseOublieCommand.Execute(null);
        var oubli = Assert.IsType<MotDePasseOublieView>(principal.EcranActuel);

        ((MotDePasseOublieViewModel)oubli.DataContext!).RetourConnexionCommand.Execute(null);
        Assert.IsType<ConnexionView>(principal.EcranActuel);
    }
}
