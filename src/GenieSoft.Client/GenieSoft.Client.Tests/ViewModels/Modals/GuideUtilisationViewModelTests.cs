using System.Linq;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests.ViewModels.Modals;

/// <summary>Guide d'utilisation (2026-10-28) : un seul texte, inclus dans le programme (lisible hors ligne), affiché chapitre par chapitre
/// dans l'application et converti en PDF pour l'installateur.</summary>
public class GuideUtilisationViewModelTests
{
    [Fact]
    public void Le_guide_est_inclus_dans_le_programme_et_decoupe_en_chapitres()
    {
        var vm = new GuideUtilisationViewModel();

        Assert.Equal("Guide d'utilisation", vm.Titre);
        Assert.Equal("Présentation", vm.Chapitres[0].Titre);
        Assert.Equal("1. Premiers pas", vm.Chapitres[1].Titre);
        Assert.Equal("8. En cas de problème", vm.Chapitres[^1].Titre);
        Assert.Equal(9, vm.Chapitres.Count);
        Assert.Same(vm.Chapitres[0], vm.ChapitreSelectionne);
        Assert.NotEmpty(vm.ChapitreSelectionne!.Blocs);
    }

    [Fact]
    public void Choisir_un_chapitre_affiche_son_texte_sans_repeter_son_titre()
    {
        var vm = new GuideUtilisationViewModel();

        vm.ChapitreSelectionne = vm.Chapitres[1];

        Assert.DoesNotContain(vm.ChapitreSelectionne.Blocs, b => b.Type is TypeBlocJuridique.Section or TypeBlocJuridique.Titre);
        Assert.Equal("Installer GénieSchool sur un poste", vm.ChapitreSelectionne.Blocs[0].TexteBrut);
        Assert.Equal(TypeBlocJuridique.SousSection, vm.ChapitreSelectionne.Blocs[0].Type);
    }

    [Fact]
    public void Le_guide_n_utilise_que_la_mise_en_forme_que_l_application_sait_afficher()
    {
        // Un lien, du code ou un tableau Markdown s'afficheraient tels quels, avec leurs symboles, dans la fenêtre du guide.
        var blocs = TexteJuridique.Analyser(GuideUtilisationClient.Texte);

        Assert.All(blocs, b => Assert.DoesNotMatch(@"^#|\]\(|`|^\|", b.TexteBrut));
    }
}
