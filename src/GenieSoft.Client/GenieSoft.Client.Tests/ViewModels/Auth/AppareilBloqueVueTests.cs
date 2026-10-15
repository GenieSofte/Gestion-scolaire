using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using GenieSoft.Client.ViewModels.Auth;
using GenieSoft.Client.Views.Auth;
using Xunit;

namespace GenieSoft.Client.Tests.ViewModels.Auth;

/// <summary>L'écran « poste bloqué » affiche le titre et le message que ConnexionViewModel a choisis selon la vraie cause (RAPPORT.md §98).
/// Le titre était auparavant écrit en dur « Poste non autorisé », y compris pour une simple erreur du serveur.</summary>
public class AppareilBloqueVueTests
{
    private static string[] TextesAffiches(AppareilBloqueViewModel vm)
    {
        var vue = new AppareilBloqueView { DataContext = vm };
        var fenetre = new Window { Width = 800, Height = 600, Content = vue };
        fenetre.Show();
        fenetre.UpdateLayout();
        try
        {
            return vue.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text ?? string.Empty).ToArray();
        }
        finally
        {
            fenetre.Close();
        }
    }

    [Fact]
    public void Sans_titre_precise_le_titre_reste_poste_non_autorise()
    {
        var vm = new AppareilBloqueViewModel("Un message.");

        Assert.Equal("Poste non autorisé", vm.Titre);
        Assert.Equal("Un message.", vm.Message);
    }

    [Fact]
    public void Un_titre_precise_remplace_le_titre_par_defaut()
    {
        var vm = new AppareilBloqueViewModel("Un message.", MotifBlocageLicence.TitreVerificationImpossible);

        Assert.Equal("Vérification du poste impossible", vm.Titre);
    }

    [AvaloniaFact]
    public void La_vue_affiche_le_titre_et_le_message_du_view_model()
    {
        var textes = TextesAffiches(new AppareilBloqueViewModel("Le serveur est momentanément indisponible (code 503).", MotifBlocageLicence.TitreVerificationImpossible));

        Assert.Contains("Vérification du poste impossible", textes);
        Assert.Contains("Le serveur est momentanément indisponible (code 503).", textes);
        Assert.DoesNotContain("Poste non autorisé", textes);
    }

    [AvaloniaFact]
    public void La_vue_garde_poste_non_autorise_pour_un_vrai_refus()
    {
        var motif = MotifBlocageLicence.Refuse();

        var textes = TextesAffiches(new AppareilBloqueViewModel(motif.Message, motif.Titre));

        Assert.Contains("Poste non autorisé", textes);
        Assert.Contains(MotifBlocageLicence.MessageRefus, textes);
    }
}
